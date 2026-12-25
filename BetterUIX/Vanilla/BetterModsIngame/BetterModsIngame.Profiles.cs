using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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
using Vintagestory.Client.NoObf;
using FitText = BetterUIX.Controls.Vanilla.UixBetterModsFitText;

namespace BetterUIX.Vanilla;

/// <summary>
/// Mod Profiles: the profile list (native layout) or tab strip (classic), the filter chips, the toggle-all box, the static rules, the
/// buttons and texts, and the "nothing found" text in an empty list. The mods themselves: <c>BetterModsIngame.Cells.cs</c>.
/// </summary>
internal static partial class BetterModsIngame
{
    private static string? profilesComposer;
    private static string? profilesKey;
    private static string? listKey;
    private static string? applyKey;
    private static Type? profileListType;
    private static Type? profileTabsType;
    private static AccessTools.FieldRef<object, string>? filterText;
    private static AccessTools.FieldRef<object, int>? chipFilter;
    private static AccessTools.FieldRef<object, int>? activeIndex;
    private static AccessTools.FieldRef<object, int>? bakedActiveTab;
    private static AccessTools.FieldRef<object, int>? bakedHoveredTab;
    private static AccessTools.FieldRef<object, int>? selectedChip;
    private static AccessTools.FieldRef<object, int>? bulkState;
    private static FieldInfo? chipsField;
    private static MethodInfo? chipText;
    private static MethodInfo? chipLabel;

    /// <summary>The window (the one that composed last) and its "a menu or panel is open".</summary>
    private static object? profilesDialog;

    private static System.Func<bool>? popupOpen;

    /// <summary>The mod list of the window composed last, and whether its chips narrow it (native layout only).</summary>
    private static GuiElementCellList<ModCellEntry>? modList;

    private static bool chipsNarrow;

    /// <summary>Which element draws the text of an empty list: the toggle-all box, or the chips of a window without a toolbar.</summary>
    private static GuiElement? emptyDrawer;

    private static EmptyText? emptyText;
    private static readonly Dictionary<UixIcon, (UixIconTexture Texture, double Scale)> BulkIcons = new();

    private static void ApplyProfiles(Patcher patcher)
    {
        Type dialog = TypeOf(UixBetterModsIngameContract.ProfilesDialog);
        profilesComposer = BetterModsPatcher.Constant(dialog, "ComposerName");
        profilesKey = BetterModsPatcher.Constant(dialog, "TabsKey");
        listKey = BetterModsPatcher.Constant(dialog, "ListKey");
        applyKey = BetterModsPatcher.Constant(TypeOf(UixBetterModsIngameContract.ProfileUi), "ApplyButtonKey");
        profileListType = TypeOf(UixBetterModsIngameContract.ProfileList);
        profileTabsType = TypeOf(UixBetterModsIngameContract.ProfileTabs);
        filterText = Field<string>(UixBetterModsIngameContract.ProfilesDialog, "filterText");
        chipFilter = Field<int>(UixBetterModsIngameContract.ProfilesDialog, "chipFilter");
        activeIndex = Field<int>(UixBetterModsIngameContract.ProfileTabs, "ActiveIndex");
        bakedActiveTab = OptionalInt(UixBetterModsIngameContract.ProfileTabs, UixBetterModsIngameContract.BakedActiveTab);
        bakedHoveredTab = OptionalInt(UixBetterModsIngameContract.ProfileTabs, UixBetterModsIngameContract.BakedHoveredTab);
        selectedChip = Field<int>(UixBetterModsIngameContract.ModChips, "selected");
        bulkState = Field<int>(UixBetterModsIngameContract.BulkToggle, "State");
        chipsField = AccessTools.DeclaredField(TypeOf(UixBetterModsIngameContract.ModChips), "chips");
        chipText = Method(UixBetterModsIngameContract.ChipRules, "Text");
        chipLabel = Method(UixBetterModsIngameContract.ChipRules, "Label");

        patcher.Patch(Method(UixBetterModsIngameContract.ProfilesDialog, "Compose"), prefix: nameof(ProfilesDialogPrefix));
        patcher.Patch(ComposerCompose(), prefix: nameof(ProfilesComposePrefix));
        patcher.Patch(Method(UixBetterModsIngameContract.ProfileTabs, "ComposeStrip"), postfix: nameof(TabStripPostfix));
        patcher.Patch(Method(UixBetterModsIngameContract.ProfileTabs, "ComposeHighlight"), postfix: nameof(TabHighlightPostfix));
        patcher.Patch(Method(UixBetterModsIngameContract.ProfileList, "ComposeList"), postfix: nameof(ProfileListPostfix));
        patcher.Patch(Method(UixBetterModsIngameContract.ProfileList, "ComposeHover"), postfix: nameof(ProfileHoverPostfix));
        patcher.Patch(Method(UixBetterModsIngameContract.ProfileList, nameof(GuiElement.RenderInteractiveElements)), prefix: nameof(ProfileListRenderPrefix));
        patcher.Patch(Method(UixBetterModsIngameContract.ModChips, "ComposeRow"), postfix: nameof(ChipRowPostfix));
        patcher.Patch(Method(UixBetterModsIngameContract.ModChips, "ComposeHover"), postfix: nameof(ChipHoverPostfix));
        patcher.Patch(Method(UixBetterModsIngameContract.ModChips, nameof(GuiElement.RenderInteractiveElements)), postfix: nameof(ChipsRenderPostfix));
        patcher.Replace(Method(UixBetterModsIngameContract.BulkToggle, nameof(GuiElement.ComposeElements)), nameof(BulkComposePrefix));
        patcher.Replace(Method(UixBetterModsIngameContract.BulkToggle, nameof(GuiElement.RenderInteractiveElements)), nameof(BulkRenderPrefix));
        patcher.Replace(Method(UixBetterModsIngameContract.Chrome, nameof(GuiElement.ComposeElements)), nameof(RulesPrefix));
        ApplyCells(patcher);
    }

    // ---------- the window ----------

    /// <summary><c>GuiDialogModProfiles.Compose</c> PREFIX: remembers the window, whose filter says what an empty list means.</summary>
    public static void ProfilesDialogPrefix(object __instance)
    {
        if (ReferenceEquals(profilesDialog, __instance))
        {
            return;
        }
        profilesDialog = __instance;
        MethodInfo? open = AccessTools.DeclaredMethod(__instance.GetType(), "PopupOpen", Type.EmptyTypes);
        popupOpen = open?.ReturnType == typeof(bool) ? open.CreateDelegate<System.Func<bool>>(__instance) : null;
    }

    public static void ProfilesComposePrefix(GuiComposer __instance)
        => Decorate(ProfilesName, ProfilesOn, __instance, profilesComposer, static (composer, theme, undo) =>
        {
            Dictionary<string, GuiElement> interactive = interactiveElements!(composer);
            interactive.TryGetValue(profilesKey!, out GuiElement? profiles);
            interactive.TryGetValue(listKey!, out GuiElement? list);
            Type? type = profiles?.GetType();
            UixBetterModsProfilesLayout layout = UixBetterModsProfiles.LayoutOf(type == profileListType, type == profileTabsType,
                list is GuiElementCellList<ModCellEntry>);
            if (layout == UixBetterModsProfilesLayout.Unknown)
            {
                return false;
            }
            ReportSkippedHooks();
            modList = (GuiElementCellList<ModCellEntry>)list!;
            chipsNarrow = layout == UixBetterModsProfilesLayout.Native;
            emptyDrawer = OfType(interactive, UixBetterModsIngameContract.BulkToggle) ?? OfType(interactive, UixBetterModsIngameContract.ModChips);
            if (!chipsNarrow)
            {
                BakeTabsAgain(profiles!);
                undo.Add(() => BakeTabsAgain(profiles!));
            }
            Buttons(interactive, chipsNarrow ? applyKey : UixBetterModsProfiles.ClassicApply(PlacedButtons(interactive)), undo);
            foreach (GuiElement element in staticElements!(composer).Values.Concat(interactive.Values))
            {
                Text(element, theme, undo);
            }
            return true;
        });

    private static GuiElement? OfType(Dictionary<string, GuiElement> elements, string type)
        => elements.Values.FirstOrDefault(e => string.Equals(e.GetType().FullName, type, StringComparison.Ordinal));

    /// <summary>A field BetterUIX can do without: null when this BetterMods does not have it.</summary>
    private static AccessTools.FieldRef<object, int>? OptionalInt(string type, string name)
        => AccessTools.DeclaredField(TypeOf(type), name) is { } field && field.FieldType == typeof(int) ? AccessTools.FieldRefAccess<object, int>(field) : null;

    /// <summary>
    /// BetterMods bakes the viewed and the hovered tab only when another tab becomes it, so a recompose alone would leave them in the colours
    /// of before (another theme, or a restyle that went off). -1 is its own "not baked yet".
    /// </summary>
    private static void BakeTabsAgain(GuiElement tabs)
    {
        if (bakedActiveTab is not null)
        {
            bakedActiveTab(tabs) = -1;
        }
        if (bakedHoveredTab is not null)
        {
            bakedHoveredTab(tabs) = -1;
        }
    }

    private static List<UixBetterModsPlacedButton> PlacedButtons(Dictionary<string, GuiElement> interactive)
        => interactive.Where(e => e.Value is GuiElementTextButton)
            .Select(e => new UixBetterModsPlacedButton(e.Key, e.Value.Bounds.Alignment switch
            {
                EnumDialogArea.LeftFixed => UixBetterModsButtonSide.Left,
                EnumDialogArea.CenterFixed => UixBetterModsButtonSide.Middle,
                EnumDialogArea.RightFixed => UixBetterModsButtonSide.Right,
                _ => UixBetterModsButtonSide.None,
            }, e.Value.Bounds.fixedOffsetX)).ToList();

    /// <summary>Whether a menu or the rename panel is open over the window: nothing under it shows a hover.</summary>
    private static bool ProfilesPopupOpen() => popupOpen?.Invoke() == true;

    // ---------- tab strip (classic layout) ----------

    /// <summary>
    /// <c>GuiElementProfileTabs.ComposeStrip</c> POSTFIX: the tabs that are not viewed and the hairline under them. The viewed tab's name is
    /// left out, because <see cref="TabHighlightPostfix"/> draws it over this texture.
    /// </summary>
    public static void TabStripPostfix(GuiElement __instance, string[] ___tabNames, int[] ___tabWidths, double[] ___tabOffsets, double ___scrollOffset,
        ref LoadedTexture ___stripTexture)
    {
        if (InProfiles(__instance) is not { } rt)
        {
            return;
        }
        try
        {
            UixTheme theme = rt.Theme;
            ElementBounds b = __instance.Bounds;
            int width = Math.Max(1, (int)b.InnerWidth + 1);
            int height = Math.Max(1, (int)b.InnerHeight + 1);
            int viewed = activeIndex!(__instance);
            double left = b.renderX;
            double scroll = ___scrollOffset;
            (string[] names, int[] widths, double[] offsets) = (___tabNames, ___tabWidths, ___tabOffsets);
            Bake(elementApi!(__instance), width, height, ref ___stripTexture, ctx =>
            {
                TabRule(ctx, theme, width, height);
                UixVisual tab = Look(UixModsScreenStyles.ProfileTabClass, theme);
                for (int i = 0; i < names.Length; i++)
                {
                    // Where the viewed / hovered tab's own texture is put: whole px of the screen.
                    int x = (int)(left - scroll + offsets[i]) - (int)left;
                    if (i != viewed && x + widths[i] >= 0 && x <= width)
                    {
                        TabText(ctx, theme, tab, names[i], x, widths[i], height, underline: false);
                    }
                }
            }, straightAlpha: true);
        }
        catch (Exception ex)
        {
            Fail(ProfilesName, ex);
        }
    }

    /// <summary><c>GuiElementProfileTabs.ComposeHighlight</c> POSTFIX: the viewed tab (underlined) or the one under the pointer.</summary>
    public static void TabHighlightPostfix(GuiElement __instance, int __0, ref LoadedTexture __1, string[] ___tabNames, int[] ___tabWidths)
    {
        if (__0 < 0 || __0 >= ___tabWidths.Length || InProfiles(__instance) is not { } rt)
        {
            return;
        }
        try
        {
            UixTheme theme = rt.Theme;
            bool viewed = __0 == activeIndex!(__instance);
            string name = ___tabNames[__0];
            int width = ___tabWidths[__0];
            ElementBounds bounds = __instance.Bounds;
            int height = Math.Max(1, (int)__instance.Bounds.InnerHeight + 1);
            Bake(elementApi!(__instance), width, height, ref __1, ctx =>
            {
                UixVisual v = viewed ? Look(UixModsScreenStyles.ProfileTabViewedClass, theme)
                    : UixStyleRegistry.Resolve(UixModsScreenStyles.ProfileTabClass, theme).Hover;
                if (!viewed)
                {
                    // Drawn over the strip, which has this name too: cover it, else it shows through the fill beside the new one.
                    Rectangle(ctx, WindowColor(theme, bounds), 0, 0, width, height);
                    TabRule(ctx, theme, width, height);
                }
                ModsPaint.Fill(ctx, v with { BorderWidth = 0f }, 0, 0, width, height);
                TabText(ctx, theme, v, name, 0, width, height, underline: viewed);
            });
        }
        catch (Exception ex)
        {
            Fail(ProfilesName, ex);
        }
    }

    /// <summary>The hairline under the tab strip.</summary>
    private static void TabRule(Context ctx, UixTheme theme, double width, double height)
    {
        UixVisual line = Look(UixStatusBarStyles.StatusBarClass, theme);
        double thickness = UixPixel.Line(line.BorderWidth, (float)ModsPaint.Scale);
        Rectangle(ctx, line.BorderColor, 0, height - thickness, width, thickness);
    }

    /// <summary>The opaque colour of the window behind an element (its surface runs from top to bottom).</summary>
    private static UixColor WindowColor(UixTheme theme, ElementBounds element)
    {
        UixVisual window = UixLegacyStyles.DialogBackground(theme, shade: false, 1f, 0f).Surface;
        double part = element.ParentBounds is { OuterHeight: > 0 } parent ? (element.absY + element.InnerHeight / 2 - parent.absY) / parent.OuterHeight : 0;
        return UixColor.Lerp(window.FillFrom, window.FillTo, (float)Math.Clamp(part, 0, 1)) with { A = 1f };
    }

    private static void TabText(Context ctx, UixTheme theme, in UixVisual tab, string name, double x, double width, double height, bool underline)
    {
        FitText fit = Fit(theme, name, "", 0, theme.Typography.Sizes.Base, UixBetterModsIngameLayout.TabTextRoom(width, ModsPaint.Scale));
        CairoFont font = ModsPaint.Font(theme, fit.Size, theme.Typography.BodyWeight, Ink(tab));
        ModsPaint.Line(ctx, font, fit.Label, x + GuiElement.scaled(UixBetterModsIngameLayout.TabPadX), height / 2);
        if (underline)
        {
            double thickness = Math.Max(1, Math.Round(GuiElement.scaled(UixBetterModsIngameLayout.TabUnderline)));
            Rectangle(ctx, tab.BorderColor, x, height - thickness, width, thickness);
        }
    }

    /// <summary>
    /// A text and what follows it, at a size where both stay in <paramref name="room"/> px. BetterMods gave the box the width of the text in
    /// the game's font, which can be less than ours needs.
    /// </summary>
    private static FitText Fit(UixTheme theme, string label, string after, double gap, float size, double room)
        => FitText.Of(label, after, (float)gap, (float)room, size, theme.Typography.Sizes.Xs,
            (text, s) => (float)ModsPaint.Width(ModsPaint.Font(theme, s, theme.Typography.BodyWeight, UixColor.White), text));

    private static void Rectangle(Context ctx, UixColor color, double x, double y, double w, double h)
    {
        ctx.SetSourceRGBA(color.R, color.G, color.B, color.A);
        ctx.Rectangle(x, y, w, h);
        ctx.Fill();
    }

    // ---------- profile list (native layout) ----------

    /// <summary><c>GuiElementProfileList.ComposeList</c> POSTFIX: the names, the viewed profile's plate and accent bar, the applied one's dot.</summary>
    public static void ProfileListPostfix(GuiElement __instance, string[] ___names, int ___appliedIndex, double ___scrollOffset, ref LoadedTexture ___listTexture)
    {
        if (InProfiles(__instance) is not { } rt)
        {
            return;
        }
        try
        {
            UixTheme theme = rt.Theme;
            int width = Math.Max(1, (int)__instance.Bounds.InnerWidth + 1);
            int height = Math.Max(1, (int)__instance.Bounds.InnerHeight + 1);
            int viewed = activeIndex!(__instance);
            (string[] names, int applied, double scroll) = (___names, ___appliedIndex, ___scrollOffset);
            Bake(elementApi!(__instance), width, height, ref ___listTexture, ctx =>
            {
                double s = ModsPaint.Scale;
                double pitch = GuiElement.scaled(UixBetterModsIngameLayout.ProfileItem + UixBetterModsIngameLayout.ProfileGap);
                double item = GuiElement.scaled(UixBetterModsIngameLayout.ProfileItem);
                double textX = GuiElement.scaled(UixBetterModsIngameLayout.ProfileLabelX);
                double dot = GuiElement.scaled(UixBetterModsIngameLayout.Dot);
                for (int i = UixBetterModsIngameLayout.FirstVisible(scroll, pitch); i < names.Length; i++)
                {
                    double y = i * pitch - scroll;
                    if (y > height)
                    {
                        break;
                    }
                    UixVisual v = Look(i == viewed ? UixNavigationStyles.ItemSelectedClass : UixNavigationStyles.ItemClass, theme);
                    if (i == viewed)
                    {
                        ModsPaint.Fill(ctx, v, 0, y, width - 1, item);
                        UixRect bar = UixProfileAccent.Rect(ModsPaint.Rect(0, y, width - 1, item), (float)s);
                        ModsPaint.Fill(ctx, Look(UixModsScreenStyles.ProfileAccentClass, theme), bar.X, bar.Y, bar.Width, bar.Height);
                    }
                    CairoFont font = ModsPaint.Font(theme, theme.Typography.Sizes.Base, i == viewed ? theme.Typography.HeadingWeight : theme.Typography.BodyWeight, Ink(v));
                    double right = UixBetterModsIngameLayout.ProfileTextRight(width, i == applied, s);
                    ModsPaint.Line(ctx, font, ModsPaint.Elide(names[i], font, right - textX), textX, y + item / 2);
                    if (i == applied)
                    {
                        ModsPaint.Fill(ctx, Look(UixModsScreenStyles.ProfileTabAppliedClass, theme) with { BorderWidth = 0f },
                            width - GuiElement.scaled(UixBetterModsIngameLayout.DotRight) - dot, y + (item - dot) / 2, dot, dot);
                    }
                }
            });
        }
        catch (Exception ex)
        {
            Fail(ProfilesName, ex);
        }
    }

    /// <summary>
    /// <c>GuiElementProfileList.ComposeHover</c> POSTFIX: an empty texture. BetterMods lays its wash over the name;
    /// <see cref="ProfileListRenderPrefix"/> draws ours under it.
    /// </summary>
    public static void ProfileHoverPostfix(GuiElement __instance, ref LoadedTexture ___hoverTexture)
    {
        if (InProfiles(__instance) is null)
        {
            return;
        }
        try
        {
            Bake(elementApi!(__instance), 2, 2, ref ___hoverTexture, static _ => { });
        }
        catch (Exception ex)
        {
            Fail(ProfilesName, ex);
        }
    }

    /// <summary><c>GuiElementProfileList.RenderInteractiveElements</c> PREFIX (never skips): the plate of the profile under the pointer.</summary>
    public static void ProfileListRenderPrefix(GuiElement __instance, string[] ___names, double ___scrollOffset)
    {
        if (InProfiles(__instance) is not { } rt)
        {
            return;
        }
        try
        {
            ICoreClientAPI api = elementApi!(__instance);
            ElementBounds b = __instance.Bounds;
            int mx = api.Input.MouseX;
            int my = api.Input.MouseY;
            if (!b.PointInside(mx, my) || ProfilesPopupOpen())
            {
                return;
            }
            double s = ModsPaint.Scale;
            int hovered = UixModManagerLayout.ProfileIndexAt((my - b.absY) / s, ___scrollOffset / s, ___names.Length);
            if (hovered < 0 || hovered == activeIndex!(__instance))
            {
                return;
            }
            double y = b.renderY + hovered * GuiElement.scaled(UixBetterModsIngameLayout.ProfileItem + UixBetterModsIngameLayout.ProfileGap) - ___scrollOffset;
            api.Render.PushScissor(b, true);
            try
            {
                UixVisual hover = UixStyleRegistry.Resolve(UixNavigationStyles.ItemClass, rt.Theme).Hover;
                rt.Shapes.Draw(hover.ToShapeStyle(ModsPaint.Rect((int)b.renderX, y, (int)b.InnerWidth, GuiElement.scaled(UixBetterModsIngameLayout.ProfileItem)),
                    rt.Theme, (float)s), UixZ.Base);
            }
            finally
            {
                api.Render.PopScissor();
            }
        }
        catch (Exception ex)
        {
            Fail(ProfilesName, ex);
        }
    }

    // ---------- chips ----------

    /// <summary><c>GuiElementModChips.ComposeRow</c> POSTFIX: the whole row.</summary>
    public static void ChipRowPostfix(GuiElement __instance, double[] ___unscaledWidths, int[] ___counts, ref LoadedTexture ___texture)
    {
        if (InProfiles(__instance) is not { } rt)
        {
            return;
        }
        try
        {
            UixTheme theme = rt.Theme;
            ElementBounds b = __instance.Bounds;
            double height = b.InnerHeight;
            var chips = (Array)chipsField!.GetValue(__instance)!;
            int selected = selectedChip!(__instance);
            (double[] widths, int[] counts) = (___unscaledWidths, ___counts);
            Bake(elementApi!(__instance), (int)b.InnerWidth + 1, (int)height + 1, ref ___texture, ctx =>
            {
                for (int i = 0; i < chips.Length; i++)
                {
                    object chip = chips.GetValue(i)!;
                    UixVisual v = Look(Convert.ToInt32(chip) == selected ? UixFeedbackStyles.ChipSelectedClass : UixFeedbackStyles.ChipClass, theme);
                    PaintChip(ctx, theme, v, chip, counts, GuiElement.scaled(UixBetterModsIngameLayout.ChipX(widths, i)), GuiElement.scaled(widths[i]), height);
                }
            });
        }
        catch (Exception ex)
        {
            Fail(ProfilesName, ex);
        }
    }

    /// <summary><c>GuiElementModChips.ComposeHover</c> POSTFIX: the chip under the pointer, drawn over the row.</summary>
    public static void ChipHoverPostfix(GuiElement __instance, int __0, double[] ___unscaledWidths, int[] ___counts, ref LoadedTexture ___hoverTexture)
    {
        if (__0 < 0 || InProfiles(__instance) is not { } rt)
        {
            return;
        }
        try
        {
            UixTheme theme = rt.Theme;
            object chip = ((Array)chipsField!.GetValue(__instance)!).GetValue(__0)!;
            double width = GuiElement.scaled(___unscaledWidths[__0]);
            double height = __instance.Bounds.InnerHeight;
            int[] counts = ___counts;
            Bake(elementApi!(__instance), (int)width, (int)height, ref ___hoverTexture,
                ctx => PaintChip(ctx, theme, UixStyleRegistry.Resolve(UixFeedbackStyles.ChipClass, theme).Hover, chip, counts, 0, width, height));
        }
        catch (Exception ex)
        {
            Fail(ProfilesName, ex);
        }
    }

    /// <summary>
    /// <c>GuiElementModChips.RenderInteractiveElements</c> POSTFIX: the text of an empty list when the window has no toggle-all box
    /// (BetterMods then failed to add its toolbar; the chips still filter).
    /// </summary>
    public static void ChipsRenderPostfix(GuiElement __instance)
    {
        if (!ReferenceEquals(emptyDrawer, __instance) || InProfiles(__instance) is not { } rt)
        {
            return;
        }
        try
        {
            RenderEmptyText(elementApi!(__instance), rt.Theme);
        }
        catch (Exception ex)
        {
            Fail(ProfilesName, ex);
        }
    }

    private static void PaintChip(Context ctx, UixTheme theme, in UixVisual v, object chip, int[] counts, double x, double width, double height)
    {
        ModsPaint.Fill(ctx, v, x, 0, width, height);
        int index = Convert.ToInt32(chip);
        (string label, string count) = UixBetterModsIngameLayout.ChipText(
            chipText!.Invoke(null, new[] { chip, index < counts.Length ? counts[index] : 0 }) as string, chipLabel!.Invoke(null, new[] { chip }) as string);
        double gap = GuiElement.scaled(UixBetterModsIngameLayout.ChipCountGap);
        FitText fit = Fit(theme, label, count, gap, theme.Typography.Sizes.Sm, UixBetterModsIngameLayout.ChipTextRoom(width, ModsPaint.Scale));
        CairoFont font = ModsPaint.Font(theme, fit.Size, theme.Typography.BodyWeight, Ink(v));
        double labelWidth = ModsPaint.Width(font, fit.Label);
        double left = x + (width - labelWidth - (fit.After.Length == 0 ? 0 : gap + ModsPaint.Width(font, fit.After))) / 2;
        ModsPaint.Line(ctx, font, fit.Label, left, height / 2);
        CairoFont muted = ModsPaint.Font(theme, fit.Size, theme.Typography.BodyWeight, Look(UixModsScreenStyles.NoteClass, theme).TextColor);
        ModsPaint.Line(ctx, muted, fit.After, left + labelWidth + gap, height / 2);
    }

    // ---------- toggle-all box ----------

    /// <summary>
    /// <c>GuiElementBulkToggle.ComposeElements</c> PREFIX: skips BetterMods' well in the window's static texture (it would show under the
    /// smaller box) and the two fills baked for it. Skipped callees: the game's static drawing helpers and BetterMods' private
    /// <c>ComposeFills</c>.
    /// </summary>
    public static bool BulkComposePrefix(GuiElement __instance)
    {
        if (InProfiles(__instance) is null)
        {
            return true;
        }
        __instance.Bounds.CalcWorldBounds();
        return false;
    }

    /// <summary>
    /// <c>GuiElementBulkToggle.RenderInteractiveElements</c> PREFIX: the box (<c>checkbox</c>, <c>checkbox.checked</c>,
    /// <c>mods.bulk.mixed</c>) in the middle of BetterMods' square, and the text of an empty list (BetterMods composes this box whenever a
    /// filter can hide mods).
    /// </summary>
    public static bool BulkRenderPrefix(GuiElement __instance)
    {
        if (InProfiles(__instance) is not { } rt)
        {
            return true;
        }
        try
        {
            ICoreClientAPI api = elementApi!(__instance);
            UixTheme theme = rt.Theme;
            float s = (float)ModsPaint.Scale;
            var state = (UixTriState)bulkState!(__instance);
            bool enabled = __instance is not GuiElementControl { Enabled: false };
            ElementBounds b = __instance.Bounds;
            bool hot = enabled && b.PointInside(api.Input.MouseX, api.Input.MouseY) && !ProfilesPopupOpen();
            UixStateStyles styles = UixStyleRegistry.Resolve(UixModsScreenStyles.BulkClass(state), theme);
            UixVisual v = !enabled ? styles.Disabled : hot ? styles.Hover : styles.Normal;
            UixRect box = UixBetterModsIngameLayout.Centred(b.renderX, b.renderY, b.OuterWidth, b.OuterHeight, UixFormMetrics.CheckSize * s);
            rt.Shapes.Draw(v.ToShapeStyle(box, theme, s), UixZ.Base);
            if (state != UixTriState.None)
            {
                BulkIcon(api, state == UixTriState.All ? UixIcon.Check : UixIcon.Dash).RenderCentered(box.CenterX, box.CenterY, Ink(v), UixZ.Base);
            }
            if (ReferenceEquals(emptyDrawer, __instance))
            {
                RenderEmptyText(api, theme);
            }
            return false;
        }
        catch (Exception ex)
        {
            Fail(ProfilesName, ex);
            return true;
        }
    }

    private static UixIconTexture BulkIcon(ICoreClientAPI api, UixIcon icon)
    {
        double s = ModsPaint.Scale;
        if (BulkIcons.TryGetValue(icon, out (UixIconTexture Texture, double Scale) entry) && Math.Abs(entry.Scale - s) < 1e-6)
        {
            return entry.Texture;
        }
        entry.Texture?.Dispose();
        var texture = new UixIconTexture(api);
        texture.Generate(icon, UixFormMetrics.CheckIconSize);
        BulkIcons[icon] = (texture, s);
        return texture;
    }

    // ---------- rules ----------

    /// <summary>
    /// <c>GuiElementModManagerChrome.ComposeElements</c> PREFIX: the sidebar's divider and the status bar's rule in the status bar's border
    /// colour instead of BetterMods' engraved lines (static texture, so they cannot be drawn over). Skipped callees: Cairo only.
    /// </summary>
    public static bool RulesPrefix(GuiElement __instance, Context __0, object ___rules)
    {
        if (InProfiles(__instance) is not { } rt)
        {
            return true;
        }
        try
        {
            ElementBounds b = __instance.Bounds;
            b.CalcWorldBounds();
            UixVisual bar = Look(UixStatusBarStyles.StatusBarClass, rt.Theme);
            double thickness = UixPixel.Line(bar.BorderWidth, (float)ModsPaint.Scale);
            // Read everything before drawing, so that a failure leaves nothing half-drawn under BetterMods' lines.
            var rules = new List<(double X, double Y, double W, double H)>();
            foreach (object rule in (IEnumerable)___rules)
            {
                double Side(string name) => GuiElement.scaled((double)AccessTools.Property(rule.GetType(), name).GetValue(rule)!);
                (double w, double h) = (Side("Width"), Side("Height"));
                rules.Add((Math.Floor(b.drawX + Side("X")), Math.Floor(b.drawY + Side("Y")), h > w ? thickness : w, h > w ? h : thickness));
            }
            foreach ((double x, double y, double w, double h) in rules)
            {
                Rectangle(__0, bar.BorderColor, x, y, w, h);
            }
            return false;
        }
        catch (Exception ex)
        {
            Fail(ProfilesName, ex);
            return true;
        }
    }

    // ---------- "nothing found" ----------

    /// <summary>The icon and lines of an empty list; made again only when what they say, the theme or the scale changes.</summary>
    private sealed class EmptyText : IDisposable
    {
        private readonly UixIconTexture icon;
        private readonly UixTextTexture line;
        private readonly UixTextTexture hint;
        private (string Filter, int Chip, int Version, double Scale, int Width) shown = ("", -1, -1, 0, 0);

        public EmptyText(ICoreClientAPI api)
        {
            Api = api;
            icon = new UixIconTexture(api);
            line = new UixTextTexture(api);
            hint = new UixTextTexture(api);
        }

        public ICoreClientAPI Api { get; }

        /// <summary>Draws it in the middle of <paramref name="area"/>.</summary>
        public void Render(UixTheme theme, ElementBounds area, string filter, int chip)
        {
            double s = ModsPaint.Scale;
            var now = (filter, chip, MainMenuUi.Version, s, (int)area.InnerWidth);
            if (now != shown)
            {
                shown = now;
                Generate(theme, filter, chip, area.InnerWidth);
            }
            UixColor muted = Look(UixModsScreenStyles.EmptyClass, theme).TextColor;
            float cx = (float)(area.renderX + area.InnerWidth / 2);
            float cy = (float)(area.renderY + area.InnerHeight / 2);
            (bool showsIcon, double lineY, double hintY) = UixBetterModsIngameLayout.EmptyPlaces(area.InnerHeight / s);
            if (showsIcon)
            {
                icon.RenderCentered(cx, cy + (float)GuiElement.scaled(UixBetterModsIngameLayout.EmptyIconY), muted, UixZ.Base);
            }
            RenderCentred(line, cx, cy + (float)GuiElement.scaled(lineY), theme.Colors.Text);
            RenderCentred(hint, cx, cy + (float)GuiElement.scaled(hintY), muted);
        }

        private static void RenderCentred(UixTextTexture text, float cx, float cy, UixColor color)
        {
            if (!text.IsEmpty)
            {
                text.Render(UixPixel.RoundHalfUp(cx - text.Width / 2f), UixPixel.RoundHalfUp(cy - text.Height / 2f), color, UixZ.Base);
            }
        }

        private void Generate(UixTheme theme, string filter, int chip, double width)
        {
            icon.Generate(UixIcon.Search, (float)UixBetterModsIngameLayout.EmptyIcon);
            string what = filter.Length > 0 ? filter : ChipName(chip);
            CairoFont font = ModsPaint.Font(theme, (float)UixBetterModsIngameLayout.EmptyLineSize, theme.Typography.HeadingWeight, UixColor.White);
            string text = MainMenuUi.Text(UixModManagerText.EmptyKey, UixModManagerText.Empty).Replace("{0}", what, StringComparison.Ordinal);
            line.Generate(ModsPaint.Elide(text, font, width), font);
            CairoFont small = ModsPaint.Font(theme, (float)UixBetterModsIngameLayout.EmptyHintSize, theme.Typography.BodyWeight, UixColor.White);
            string note = filter.Length > 0 ? MainMenuUi.Text(UixModManagerText.EmptyHintKey, UixModManagerText.EmptyHint) : "";
            hint.Generate(ModsPaint.Elide(note, small, width), small);
        }

        private static string ChipName(int chip)
            => chipLabel!.Invoke(null, new[] { Enum.ToObject(chipLabel.GetParameters()[0].ParameterType, chip) }) as string ?? "";

        public void Dispose()
        {
            icon.Dispose();
            line.Dispose();
            hint.Dispose();
        }
    }

    private static void RenderEmptyText(ICoreClientAPI api, UixTheme theme)
    {
        if (modList is not { } list || profilesDialog is not { } dialog || list.elementCells.Count > 0 || list.Bounds.ParentBounds is not { } area)
        {
            return;
        }
        string filter = (filterText!(dialog) ?? "").Trim();
        int chip = chipsNarrow ? chipFilter!(dialog) : 0;
        if (!UixBetterModsProfiles.ShowsEmpty(0, filter, chip != 0))
        {
            return;
        }
        if (emptyText is null || !ReferenceEquals(emptyText.Api, api))
        {
            emptyText?.Dispose();
            emptyText = new EmptyText(api);
        }
        emptyText.Render(theme, area, filter, chip);
    }

    private static void ResetProfiles()
    {
        profilesDialog = null;
        popupOpen = null;
        modList = null;
        emptyDrawer = null;
        emptyText?.Dispose();
        emptyText = null;
        foreach ((UixIconTexture texture, _) in BulkIcons.Values)
        {
            texture.Dispose();
        }
        BulkIcons.Clear();
    }
}
