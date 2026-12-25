using System;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla.MainMenu.ModsScreen;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.Client.Gui;
using FitText = BetterUIX.Controls.Vanilla.UixBetterModsFitText;

namespace BetterUIX.Vanilla;

/// <summary>
/// The menus and the rename panel of Mod Profiles, in a world only (on the main menu <c>BetterModsBrowser</c> colours them): frame
/// (<c>bettermods.popup</c>), menu entries (<c>bettermods.menu.entry</c>, <c>dropdown.option.selected</c> for the current one with the
/// text colour of <c>bettermods.highlight</c> for its mark, <c>mods.version.remote</c> for one that is not installed), name field and Delete button. POSTFIXES on their bakes.
/// </summary>
internal static partial class BetterModsIngame
{
    /// <summary>Stroke of the check and download marks, in the icon's 24-unit box.</summary>
    private const double MarkerStroke = 2.4;

    private static System.Func<string>? renameHint;
    private static System.Func<string>? renameBlank;
    private static System.Func<string>? renameArmed;
    private static System.Func<string>? renameDelete;
    private static System.Func<string>? renameConfirm;

    private static AccessTools.FieldRef<object, string>? entryHint;
    private static AccessTools.FieldRef<object, bool>? entryHintWarns;
    private static AccessTools.FieldRef<object, bool>? entryMuted;
    private static AccessTools.FieldRef<object, bool>? entryDownload;

    /// <summary>BetterMods' own bakes of an open menu and an open rename panel, in its order.</summary>
    private static Type? menuType;

    private static MethodInfo[] menuBakes = Array.Empty<MethodInfo>();
    private static Type? panelType;
    private static MethodInfo? panelBake;
    private static MethodInfo? panelOpen;

    private static void ApplyPopups(Patcher patcher)
    {
        string entry = TypeOf(UixBetterModsPopupContract.VersionMenu).GetField("entries", AccessTools.all)?.FieldType.GetElementType()?.FullName
            ?? throw new MissingFieldException(UixBetterModsPopupContract.VersionMenu, "entries");
        entryHint = Field<string>(entry, "Hint");
        entryHintWarns = Field<bool>(entry, "HintIsWarning");
        entryMuted = Field<bool>(entry, "Muted");
        entryDownload = Field<bool>(entry, "Download");

        menuType = TypeOf(UixBetterModsPopupContract.VersionMenu);
        menuBakes = new[] { "ResetHoverBars", "ComposeBody", "ComposeFrame" }.Select(n => Method(UixBetterModsPopupContract.VersionMenu, n)).ToArray();
        Type panel = TypeOf(UixBetterModsPopupContract.RenamePanel);
        panelType = panel;
        panelBake = Method(UixBetterModsPopupContract.RenamePanel, "Compose");
        panelOpen = AccessTools.DeclaredPropertyGetter(panel, "IsOpen") ?? throw new MissingMemberException(panel.Name, "IsOpen");
        System.Func<string> Text(string name)
            => (AccessTools.DeclaredPropertyGetter(panel, name) ?? throw new MissingMemberException(panel.Name, name)).CreateDelegate<System.Func<string>>();
        renameHint = Text("HintText");
        renameBlank = Text("BlankNameText");
        renameArmed = Text("ArmedText");
        renameDelete = Text("DeleteLabel");
        renameConfirm = Text("ConfirmLabel");

        patcher.Patch(Method(UixBetterModsPopupContract.PopupChrome, "ComposeFrame"), postfix: nameof(PopupFramePostfix));
        patcher.Patch(Method(UixBetterModsPopupContract.VersionMenu, "ComposeBody"), postfix: nameof(MenuBodyPostfix));
        patcher.Patch(Method(UixBetterModsPopupContract.VersionMenu, "ComposeHover"), postfix: nameof(MenuHoverPostfix));
        patcher.Patch(Method(UixBetterModsPopupContract.RenamePanel, "ComposeBody"), postfix: nameof(RenameBodyPostfix));
        patcher.Patch(Method(UixBetterModsPopupContract.RenamePanel, "ComposeButtonState"), postfix: nameof(RenameButtonPostfix));
        patcher.Patch(ComposerCompose(), postfix: nameof(PopupsComposedPostfix));
    }

    /// <summary>
    /// After Mod Profiles was composed again (another theme, or a restyle that went off): BetterMods bakes a menu or the rename panel only
    /// when it opens, so one that is open would keep its old look. This runs BetterMods' own bakes; nothing is laid out or read anew.
    /// </summary>
    public static void PopupsComposedPostfix(GuiComposer __instance)
    {
        if (profilesComposer is null || __instance.Api is null or MainMenuAPI
            || !string.Equals(__instance.DialogName, profilesComposer, StringComparison.Ordinal))
        {
            return;
        }
        try
        {
            foreach (GuiElement element in interactiveElements!(__instance).Values)
            {
                if (element.GetType() == menuType && element is GuiElementListMenu { IsOpened: true })
                {
                    foreach (MethodInfo bake in menuBakes)
                    {
                        bake.Invoke(element, null);
                    }
                }
                else if (element.GetType() == panelType && panelOpen!.Invoke(element, null) is true)
                {
                    panelBake!.Invoke(element, null);
                }
            }
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(PopupsName, ex); // not composed again: that would end up here once more
        }
    }

    /// <summary>The runtime when the menus of a session's Mod Profiles are painted.</summary>
    private static UixRuntime? InPopups(ICoreClientAPI? api)
        => Session(ProfilesName, ProfilesOn, api) is null ? null : Session(PopupsName, ProfilesOn, api);

    /// <summary><c>PopupChrome.ComposeFrame(owner, api, width, height, ref texture, what)</c>: a hairline around the popup.</summary>
    public static void PopupFramePostfix(ICoreClientAPI __1, double __2, double __3, ref LoadedTexture __4)
    {
        if ((int)__2 < 4 || (int)__3 < 4 || InPopups(__1) is not { } rt)
        {
            return;
        }
        try
        {
            (int width, int height) = ((int)__2, (int)__3);
            UixTheme theme = rt.Theme;
            Bake(__1, width, height, ref __4, ctx =>
            {
                UixVisual frame = (Look(UixBetterModsStyles.PopupClass, theme) with { BorderColor = theme.Colors.Border, BorderWidth = 1f }).WithFill(UixColor.Transparent);
                ModsPaint.Fill(ctx, frame, 0, 0, width, height);
            });
        }
        catch (Exception ex)
        {
            Fail(PopupsName, ex);
        }
    }

    /// <summary>The popup's surface without its border (that is <see cref="PopupFramePostfix"/>'s texture).</summary>
    private static void PaintPopup(Context ctx, UixTheme theme, int width, int height)
        => ModsPaint.Fill(ctx, Look(UixBetterModsStyles.PopupClass, theme) with { BorderWidth = 0f }, 0, 0, width, height);

    // ---------- version menu, row menu ----------

    public static void MenuBodyPostfix(GuiElementListMenu __instance, double ___popupWidth, double ___popupHeight, double ___contentTop, double ___lineHeight,
        int ___firstVisible, int ___visibleCount, object[] ___entries, bool ___selectionShown, ref LoadedTexture ___dropDownTexture)
    {
        ICoreClientAPI api = elementApi!(__instance);
        if ((int)___popupWidth < 4 || (int)___popupHeight < 4 || InPopups(api) is not { } rt)
        {
            return;
        }
        try
        {
            UixTheme theme = rt.Theme;
            (int width, int height, double top, double line) = ((int)___popupWidth, (int)___popupHeight, ___contentTop, ___lineHeight);
            (int first, int end) = (___firstVisible, Math.Min(___firstVisible + ___visibleCount, __instance.Names.Length));
            int selected = ___selectionShown ? __instance.SelectedIndex : -1;
            object[] entries = ___entries;
            Bake(api, width, height, ref ___dropDownTexture, ctx =>
            {
                PaintPopup(ctx, theme, width, height);
                for (int i = first; i < end; i++)
                {
                    PaintMenuEntry(ctx, theme, __instance, i < entries.Length ? entries[i] : null, i, i == selected, hover: false, width, top + (i - first) * line, line);
                }
                if (first > 0)
                {
                    OverflowMark(ctx, theme, width / 2.0, top / 2, up: true);
                }
                if (end < __instance.Names.Length)
                {
                    OverflowMark(ctx, theme, width / 2.0, height - top / 2, up: false);
                }
            });
        }
        catch (Exception ex)
        {
            Fail(PopupsName, ex);
        }
    }

    /// <summary><c>ComposeHover(index, row)</c>: the entry under the pointer, one line high, drawn over the body.</summary>
    public static void MenuHoverPostfix(GuiElementListMenu __instance, int __0, int __1, double ___popupWidth, double ___lineHeight, object[] ___entries,
        bool ___selectionShown, LoadedTexture[] ___hoverBars)
    {
        ICoreClientAPI api = elementApi!(__instance);
        if (__0 < 0 || __0 >= __instance.Names.Length || __1 < 0 || __1 >= ___hoverBars.Length || (int)___popupWidth < 4 || InPopups(api) is not { } rt)
        {
            return;
        }
        try
        {
            UixTheme theme = rt.Theme;
            (int width, double line, int index) = ((int)___popupWidth, ___lineHeight, __0);
            object? entry = index < ___entries.Length ? ___entries[index] : null;
            bool selected = ___selectionShown && index == __instance.SelectedIndex;
            LoadedTexture bar = ___hoverBars[__1] ?? new LoadedTexture(api);
            Bake(api, width, (int)Math.Ceiling(line), ref bar, ctx => PaintMenuEntry(ctx, theme, __instance, entry, index, selected, hover: true, width, 0, line));
            ___hoverBars[__1] = bar;
        }
        catch (Exception ex)
        {
            Fail(PopupsName, ex);
        }
    }

    private static void PaintMenuEntry(Context ctx, UixTheme theme, GuiElementListMenu menu, object? entry, int index, bool selected, bool hover, int width, double top,
        double line)
    {
        double pad = GuiElement.scaled(UixBetterModsIngameLayout.MenuPad);
        UixStateStyles item = UixStyleRegistry.Resolve(UixBetterModsStyles.MenuEntryClass, theme);
        UixStateStyles row = selected ? UixStyleRegistry.Resolve(UixVanillaControlStyles.DropDownOptionSelectedClass, theme) : item;
        if (hover)
        {
            ModsPaint.Fill(ctx, row.Hover with { BorderWidth = 0f }, pad, top + 1, width - 2 * pad, line - 2);
        }
        else if (selected)
        {
            ModsPaint.Fill(ctx, row.Normal with { BorderWidth = 0f }, pad, top, width - 2 * pad, line);
        }

        bool download = entry is not null && entryDownload!(entry);
        bool muted = entry is not null && entryMuted!(entry);
        UixColor note = Look(UixModsScreenStyles.NoteClass, theme).TextColor;
        UixColor text = Ink(hover ? item.Hover : download ? Look(UixModsScreenStyles.VersionRemoteClass, theme) : item.Normal);
        if (muted && !download)
        {
            text = note; // a status line
        }
        double centre = top + line / 2;
        double markerX = pad + GuiElement.scaled(UixBetterModsIngameLayout.MenuEntryX);
        double marker = GuiElement.scaled(UixBetterModsIngameLayout.MenuMarker);
        if (selected || download)
        {
            ModsPaint.Icon(ctx, selected ? UixIcon.Check : UixIcon.Download, UixPixel.RoundHalfUp(markerX), UixPixel.RoundHalfUp(centre - marker / 2), marker,
                selected ? Look(UixBetterModsStyles.HighlightClass, theme).TextColor : text, MarkerStroke);
        }

        string hint = entry is null ? "" : entryHint!(entry) ?? "";
        double gap = GuiElement.scaled(UixBetterModsIngameLayout.MenuHintGap);
        FitText fit = Fit(theme, menu.Names[index] ?? "", hint, gap, (float)menu.Font.UnscaledFontsize, UixBetterModsIngameLayout.MenuTextRoom(width, ModsPaint.Scale));
        CairoFont font = ModsPaint.Font(theme, fit.Size, theme.Typography.BodyWeight, text);
        double x = GuiElement.scaled(UixBetterModsIngameLayout.MenuTextX);
        ModsPaint.Line(ctx, font, fit.Label, x, centre);
        if (fit.After.Length > 0)
        {
            CairoFont hintFont = ModsPaint.Font(theme, fit.Size, theme.Typography.BodyWeight,
                entryHintWarns!(entry!) ? UixBetterModsStyles.ToneColor(theme, UixBetterModsTone.Warning) : note);
            ModsPaint.Line(ctx, hintFont, fit.After, x + ModsPaint.Width(font, fit.Label) + gap, centre);
        }
    }

    /// <summary>"There is more this way", in the menu's own padding.</summary>
    private static void OverflowMark(Context ctx, UixTheme theme, double cx, double cy, bool up)
    {
        double half = GuiElement.scaled(4);
        double height = GuiElement.scaled(up ? -3 : 3);
        UixColor color = Look(UixModsScreenStyles.NoteClass, theme).TextColor;
        ctx.NewPath();
        ctx.MoveTo(cx - half, cy - height / 2);
        ctx.LineTo(cx + half, cy - height / 2);
        ctx.LineTo(cx, cy + height / 2);
        ctx.ClosePath();
        ctx.SetSourceRGBA(color.R, color.G, color.B, color.A);
        ctx.Fill();
    }

    // ---------- rename panel ----------

    public static void RenameBodyPostfix(GuiElement __instance, double ___panelX, double ___panelY, double ___panelWidth, double ___panelHeight, double ___inputX,
        double ___inputY, double ___inputWidth, double ___inputHeight, double ___buttonX, double ___buttonY, double ___buttonWidth, double ___buttonHeight,
        bool ___showDelete, bool ___deleteArmed, bool ___blankName, ref LoadedTexture ___bodyTexture)
    {
        ICoreClientAPI api = elementApi!(__instance);
        if ((int)___panelWidth < 4 || (int)___panelHeight < 4 || InPopups(api) is not { } rt)
        {
            return;
        }
        try
        {
            UixTheme theme = rt.Theme;
            (int width, int height) = ((int)___panelWidth, (int)___panelHeight);
            (bool blank, bool armed) = (___blankName, ___deleteArmed);
            var field = ModsPaint.Rect(___inputX - ___panelX, ___inputY - ___panelY, ___inputWidth, ___inputHeight);
            double right = ___panelWidth - GuiElement.scaled(UixBetterModsIngameLayout.RenamePad);
            double left = ___buttonX - ___panelX + ___buttonWidth + (___showDelete ? GuiElement.scaled(UixBetterModsIngameLayout.RenameStatusGap) : 0);
            double centre = ___buttonY - ___panelY + ___buttonHeight / 2;
            Bake(api, width, height, ref ___bodyTexture, ctx =>
            {
                PaintPopup(ctx, theme, width, height);
                ModsPaint.Fill(ctx, Look(blank ? UixFormStyles.InputInvalidClass : UixFormStyles.InputClass, theme), field.X, field.Y, field.Width, field.Height);
                string status = (blank ? renameBlank : armed ? renameArmed : renameHint)!() ?? "";
                CairoFont font = ModsPaint.Font(theme, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight,
                    blank || armed ? UixBetterModsStyles.ErrorText(theme) : Look(UixModsScreenStyles.NoteClass, theme).TextColor);
                string shown = ModsPaint.Elide(status, font, right - left);
                ModsPaint.Line(ctx, font, shown, Math.Max(left, right - ModsPaint.Width(font, shown)), centre);
            });
        }
        catch (Exception ex)
        {
            Fail(PopupsName, ex);
        }
    }

    /// <summary><c>ComposeButtonState(hovered, ref texture)</c>: Delete (outline), or Confirm (danger) after the first click.</summary>
    public static void RenameButtonPostfix(GuiElement __instance, bool __0, ref LoadedTexture __1, double ___buttonWidth, double ___buttonHeight, bool ___deleteArmed)
    {
        ICoreClientAPI api = elementApi!(__instance);
        if (___buttonWidth < 2 || ___buttonHeight < 2 || InPopups(api) is not { } rt)
        {
            return;
        }
        try
        {
            UixTheme theme = rt.Theme;
            (bool hovered, double width, double height, bool armed) = (__0, ___buttonWidth, ___buttonHeight, ___deleteArmed);
            Bake(api, (int)Math.Ceiling(width) + 1, (int)Math.Ceiling(height) + 1, ref __1, ctx =>
            {
                UixStateStyles button = UixStyleRegistry.Resolve(UixButtonStyles.ClassName(armed ? UixButtonVariant.Danger : UixButtonVariant.Outline), theme);
                UixVisual v = hovered ? button.Hover : button.Normal;
                ModsPaint.Fill(ctx, v, 0, 0, width, height);
                CairoFont font = ModsPaint.Font(theme, theme.Typography.Sizes.Sm, theme.Typography.ButtonWeight, Ink(v));
                ModsPaint.LineCentred(ctx, font, ModsPaint.Elide((armed ? renameConfirm : renameDelete)!() ?? "", font, width), 0, 0, width, height);
            });
        }
        catch (Exception ex)
        {
            Fail(PopupsName, ex);
        }
    }
}
