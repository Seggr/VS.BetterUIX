using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>Where a character creation content builder places its elements: the dialog itself, or a showcase preview frame.</summary>
/// <param name="X">Offset of the frame's top-left corner.</param>
/// <param name="Y">Offset of the frame's top-left corner.</param>
/// <param name="Suffix">Appended to every element key (showcase previews share one composer).</param>
/// <param name="Clip">Whether the class description gets a clip (the dialog); the showcase is a scroll view itself.</param>
internal readonly record struct CharacterOrigin(double X, double Y, string Suffix, bool Clip)
{
    /// <summary>The dialog itself: no offset, vanilla keys unchanged, clipped description.</summary>
    public static CharacterOrigin Dialog { get; } = new(0, 0, "", true);

    public ElementBounds Bounds(UixRect rect) => UixFixedBounds.Of(X, Y, rect); // whole units (R9)

    public string Key(string key) => key + Suffix;
}

/// <summary>One shown skin part (vanilla's filtered variant list, in vanilla's order).</summary>
internal sealed class SkinPartModel
{
    public required string Code { get; init; }

    public required string Label { get; init; }

    /// <summary>Vanilla <c>skinpartdesc-*</c> (dropdown parts only, like vanilla's hover text), or null.</summary>
    public string? Description { get; init; }

    public required bool Swatches { get; init; }

    /// <summary>Variant codes (vanilla dropdown values / colour list order).</summary>
    public required string[] Codes { get; init; }

    /// <summary>Picker: the variant names. Swatches: the colour names (tooltips).</summary>
    public required string[] Names { get; init; }

    /// <summary>Swatch colours (empty for pickers).</summary>
    public UixColor[] Colors { get; init; } = Array.Empty<UixColor>();

    public int Selected { get; init; }

    public bool ColumnBreak { get; init; }

    /// <summary>Barber: the price of changing this part (0 = unknown / free).</summary>
    public int Price { get; init; }

    /// <summary>Barber: the variant the player came in with.</summary>
    public string? Original { get; init; }

    public UixSkinPartRow Row => new(Swatches ? UixSkinPartControl.Swatches : UixSkinPartControl.Picker, Codes.Length, ColumnBreak);
}

/// <summary>The composed controls of one part (re-sync after Randomize / Last selection, barber cost badges).</summary>
internal sealed class SkinPartControls
{
    public SkinPartControls(SkinPartModel model, UixChoiceGrid? grid, UixSelect? select, UixBadge? badge)
    {
        Model = model;
        Grid = grid;
        Select = select;
        Badge = badge;
    }

    public SkinPartModel Model { get; }

    public UixChoiceGrid? Grid { get; }

    public UixSelect? Select { get; }

    public UixBadge? Badge { get; }

    /// <summary>Shows <paramref name="appliedCode"/> as selected (no change event) and the barber badge for it.</summary>
    public void Show(string? appliedCode)
    {
        int i = Array.IndexOf(Model.Codes, appliedCode);
        if (i >= 0)
        {
            if (Grid is not null)
            {
                Grid.SelectedIndex = i;
            }
            if (Select is not null)
            {
                Select.SelectedIndex = i;
            }
        }
        if (Badge is not null)
        {
            Badge.Visible = UixCharacterCreationLayout.PartCost(Model.Original, appliedCode, Model.Price) != 0;
        }
    }
}

/// <summary>What the skin tab / barber needs besides the parts: the dialog's handlers, or the showcase's reporters.</summary>
internal sealed record SkinContent(
    IReadOnlyList<SkinPartModel> Parts,
    Action<SkinPartModel, int> OnPick,
    bool ShowDressed,
    Action<bool> OnShowDressed,
    ActionConsumable OnConfirm,
    ActionConsumable? OnRandomize = null,
    ActionConsumable? OnLastSelection = null,
    ActionConsumable? OnCancel = null);

/// <summary>What the class tab needs: the arrows' and Confirm Class handlers, the counter text.</summary>
internal sealed record ClassContent(ActionConsumable OnPrevious, ActionConsumable OnNext, ActionConsumable OnConfirm, string Counter);

/// <summary>
/// Composes the BetterUIX character creation window (vanilla <see cref="GuiDialogCreateCharacter"/>: first join and <c>.charsel</c>) and
/// barber (<see cref="GuiDialogHairStyling"/>) in place of vanilla's protected <c>ComposeGuis</c> (called by
/// <see cref="CharacterCreationPatch"/> for these exact types). Composer <c>createcharacter</c> (vanilla's key and name) is installed in
/// the dialog's <c>Composers</c> before the content is added (vanilla's private <c>changeClass</c> writes into it). Vanilla's state
/// fields (<c>curTab</c>, <c>currentClassIndex</c>, <c>charNaked</c>, <c>yaw</c>, <c>charZoom</c>, barber <c>currentSkin</c>) are only read,
/// so they survive every recompose. Kept for vanilla code that reads the composer: <c>className</c> (a vanilla
/// <see cref="GuiElementDynamicText"/> with a themed font), <c>characterDesc</c> (vanilla rich text; its VTML colours are mapped to the
/// theme by <see cref="UixVtmlColors"/>) and the barber's <c>costline</c> (vanilla rich text; the private <c>chcomposer</c> is pointed at
/// our composer because <c>onToggleSkinPart</c> writes the cost into it without a null check). Vanilla's per-part keys
/// (<c>picker-*</c>, <c>dropdown-*</c>) are NOT used: vanilla's <c>OnRandomizeSkin</c> casts them and finds nothing (null-safe), our
/// pickers are re-synced from the applied skin parts instead. The preview well becomes vanilla's protected <c>insetSlotBounds</c>, so
/// vanilla keeps rendering, zooming and rotating the player model there (its widths 265 / 190 match vanilla's model offsets).
/// Layout: <see cref="UixCharacterCreationLayout"/>.
/// </summary>
internal static class UixCharacterCreationDialog
{
    public const string ComposerKey = "createcharacter";

    // Vanilla element keys read by vanilla code.
    public const string ClassNameKey = "className";
    public const string CharacterDescKey = "characterDesc";
    public const string CostLineKey = "costline";

    // BetterUIX-only keys.
    public const string TabsKey = "betteruix-tabs";
    public const string PreviewKey = "betteruix-preview";
    public const string ShowDressedKey = "betteruix-showdressed";
    public const string RandomizeKey = "betteruix-randomize";
    public const string LastSelectionKey = "betteruix-lastselection";
    public const string ConfirmKey = "betteruix-confirm";
    public const string CancelKey = "betteruix-cancel";
    public const string ClassPrevKey = "betteruix-class-prev";
    public const string ClassNextKey = "betteruix-class-next";
    public const string ClassWellKey = "betteruix-class-well";
    public const string ClassCounterKey = "betteruix-class-counter";
    public const string CostNoteKey = "betteruix-cost-note";

    public static string PartLabelKey(string code) => "betteruix-part-label-" + code;

    public static string PartKey(string code) => "betteruix-part-" + code;

    private const string TaskCode = "betteruix-charcreate";

    private static readonly Type C = typeof(GuiDialogCreateCharacter);
    private static readonly Type H = typeof(GuiDialogHairStyling);

    public static readonly MethodInfo? TargetMethod = AccessTools.DeclaredMethod(C, "ComposeGuis", Type.EmptyTypes);
    public static readonly MethodInfo? ChangeClassMethod = AccessTools.DeclaredMethod(C, "changeClass", new[] { typeof(int) });
    public static readonly MethodInfo? RandomizeMethod = AccessTools.DeclaredMethod(C, "OnRandomizeSkin", new[] { typeof(Dictionary<string, string>) });

    private static readonly MethodInfo? ToggleDressMethod = AccessTools.DeclaredMethod(C, "OnToggleDressOnOff", new[] { typeof(bool) });
    private static readonly MethodInfo? ToggleByCodeMethod = AccessTools.DeclaredMethod(C, "onToggleSkinPart", new[] { typeof(string), typeof(string) });
    private static readonly MethodInfo? ToggleByIndexMethod = AccessTools.DeclaredMethod(C, "onToggleSkinPart", new[] { typeof(string), typeof(int) });
    private static readonly MethodInfo? NextMethod = AccessTools.DeclaredMethod(C, "OnNext", Type.EmptyTypes);
    private static readonly MethodInfo? ConfirmMethod = AccessTools.DeclaredMethod(C, "OnConfirm", Type.EmptyTypes);
    private static readonly MethodInfo? TitleBarCloseMethod = AccessTools.DeclaredMethod(C, "OnTitleBarClose", Type.EmptyTypes);
    private static readonly MethodInfo? TabClickedMethod = AccessTools.DeclaredMethod(C, "onTabClicked", new[] { typeof(int) });
    private static readonly MethodInfo? AllowedPartMethod = AccessTools.DeclaredMethod(C, "AllowedSkinPartSelection", new[] { typeof(string) });
    private static readonly PropertyInfo? AllowClassProperty = AccessTools.DeclaredProperty(C, "AllowClassSelection");
    private static readonly PropertyInfo? AllowKeepCurrentProperty = AccessTools.DeclaredProperty(C, "AllowKeepCurrent");
    private static readonly FieldInfo? CharacterInvField = AccessTools.Field(C, "characterInv");
    private static readonly FieldInfo? InsetField = AccessTools.Field(C, "insetSlotBounds");
    private static readonly FieldInfo? BeforeComposeField = AccessTools.Field(C, "onBeforeCompose");
    private static readonly FieldInfo? ModSysField = AccessTools.Field(C, "modSys");
    private static readonly FieldInfo? ClassIndexField = AccessTools.Field(C, "currentClassIndex");
    private static readonly FieldInfo? CurTabField = AccessTools.Field(C, "curTab");
    private static readonly FieldInfo? CurrentSkinField = AccessTools.Field(H, "currentSkin");
    private static readonly FieldInfo? ChComposerField = AccessTools.Field(H, "chcomposer");

    /// <summary>The first vanilla member that was not found (patch not applied), or null.</summary>
    public static string? MissingMember()
    {
        (string Name, MemberInfo? Member)[] members =
        {
            ("GuiDialogCreateCharacter.ComposeGuis", TargetMethod), ("GuiDialogCreateCharacter.changeClass", ChangeClassMethod),
            ("GuiDialogCreateCharacter.OnRandomizeSkin", RandomizeMethod), ("GuiDialogCreateCharacter.OnToggleDressOnOff", ToggleDressMethod),
            ("GuiDialogCreateCharacter.onToggleSkinPart(string, string)", ToggleByCodeMethod),
            ("GuiDialogCreateCharacter.onToggleSkinPart(string, int)", ToggleByIndexMethod), ("GuiDialogCreateCharacter.OnNext", NextMethod),
            ("GuiDialogCreateCharacter.OnConfirm", ConfirmMethod), ("GuiDialogCreateCharacter.OnTitleBarClose", TitleBarCloseMethod),
            ("GuiDialogCreateCharacter.onTabClicked", TabClickedMethod), ("GuiDialogCreateCharacter.AllowedSkinPartSelection", AllowedPartMethod),
            ("GuiDialogCreateCharacter.AllowClassSelection", AllowClassProperty), ("GuiDialogCreateCharacter.AllowKeepCurrent", AllowKeepCurrentProperty),
            ("GuiDialogCreateCharacter.characterInv", CharacterInvField), ("GuiDialogCreateCharacter.insetSlotBounds", InsetField),
            ("GuiDialogCreateCharacter.onBeforeCompose", BeforeComposeField), ("GuiDialogCreateCharacter.modSys", ModSysField),
            ("GuiDialogCreateCharacter.currentClassIndex", ClassIndexField), ("GuiDialogCreateCharacter.curTab", CurTabField),
            ("GuiDialogHairStyling.currentSkin", CurrentSkinField), ("GuiDialogHairStyling.chcomposer", ChComposerField),
        };
        return members.FirstOrDefault(m => m.Member is null).Name;
    }

    // ---------- the dialog ----------

    /// <summary>Replaces <c>ComposeGuis</c>: builds and installs <c>createcharacter</c> with vanilla's side effects on the player.</summary>
    public static void Compose(GuiDialogCreateCharacter dialog, ICoreClientAPI capi, Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        bool barber = dialog is GuiDialogHairStyling;
        EnsureOwnComposeHook(dialog, barber);

        EntityPlayer entity = capi.World.Player.Entity;
        EntityBehaviorPlayerInventory inventory = entity.GetBehavior<EntityBehaviorPlayerInventory>()
            ?? throw new InvalidOperationException("The player has no inventory behavior.");
        EntityBehaviorExtraSkinnable skin = entity.GetBehavior<EntityBehaviorExtraSkinnable>()
            ?? throw new InvalidOperationException("The player has no skinnable behavior.");
        bool allowClass = (bool)AllowClassProperty!.GetValue(dialog)!;
        int curTab = (int)CurTabField!.GetValue(dialog)!;
        if (curTab is not (0 or 1) || (curTab == 1 && !allowClass))
        {
            throw new InvalidOperationException($"Unexpected character dialog tab {curTab}.");
        }

        CharacterInvField!.SetValue(dialog, capi.World.Player.InventoryManager.GetOwnInventory("character"));
        inventory.hideClothing = curTab == 0 && dialog.charNaked;
        Tesselate(entity);

        List<SkinPartModel> parts = CollectParts(dialog, skin, barber);
        float ch = ControlHeight(theme);
        float lh = LabelHeight(theme);
        string title = curTab == 0 ? Lang.Get("Customize Skin") : Lang.Get("Select character class");
        Action close = () => Call(dialog, TitleBarCloseMethod!);
        ElementBounds placement = UixMachineDialogs.Placement(EnumDialogArea.CenterMiddle, GuiStyle.DialogToScreenPadding, 0);
        UixSkinPartRow[] rows = parts.Select(p => p.Row).ToArray();

        if (barber)
        {
            var hair = (GuiDialogHairStyling)dialog;
            string note = BarberNote();
            float noteHeight = NoteHeight(note, theme);
            UixBarberGeometry b = UixCharacterCreationLayout.Barber(rows, ch, lh, noteHeight, LabelWidths(theme));
            GuiComposer composer = UixMachineDialogs.BeginShell(capi, ComposerKey, placement, b.Width, b.Height, title, close, log);
            dialog.Composers[ComposerKey] = composer;
            // Vanilla's onToggleSkinPart overrides write the cost into chcomposer's "costline" (no null check).
            ChComposerField!.SetValue(dialog, composer);
            List<SkinPartControls> controls = new();
            SkinContent content = DialogSkinContent(dialog, capi, skin, parts, controls, barber: true);
            ElementBounds preview = AddBarber(composer, capi, b, CharacterOrigin.Dialog, content, Lang.Get("cost-gear-amount", hair.getCost()), note,
                theme, controls);
            InsetField!.SetValue(dialog, preview);
            composer.Compose();
            return;
        }

        UixCharacterCreationGeometry g = UixCharacterCreationLayout.Create(rows, ch, lh, allowClass ? TabStripHeight(theme) : 0f, LabelWidths(theme));
        GuiComposer main = UixMachineDialogs.BeginShell(capi, ComposerKey, placement, g.Width, g.Height, title, close, log);
        dialog.Composers[ComposerKey] = main;
        if (allowClass)
        {
            var items = new[] { new UixTabItem(Lang.Get("tab-skinandvoice")), new UixTabItem(Lang.Get("tab-charclass")) };
            main.AddUixTabs(items, curTab, index => QueueTab(dialog, capi, index), CharacterOrigin.Dialog.Bounds(g.Tabs), UixTabsVariant.Underline,
                key: TabsKey);
        }
        if (curTab == 0)
        {
            List<SkinPartControls> controls = new();
            SkinContent content = DialogSkinContent(dialog, capi, skin, parts, controls, barber: false);
            ElementBounds preview = AddSkinTab(main, capi, g, CharacterOrigin.Dialog, content, theme, controls);
            InsetField!.SetValue(dialog, preview);
            main.Compose();
            return;
        }

        var classContent = new ClassContent(
            () => ChangeClass(dialog, main, theme, -1, log),
            () => ChangeClass(dialog, main, theme, 1, log),
            () =>
            {
                Call(dialog, ConfirmMethod!);
                return true;
            },
            "");
        ElementBounds classPreview = AddClassTab(main, capi, g, CharacterOrigin.Dialog, classContent, theme);
        InsetField!.SetValue(dialog, classPreview);
        // Vanilla order: changeClass(0) before Compose (it writes className / characterDesc and applies the class).
        Call(dialog, ChangeClassMethod!, 0);
        main.Compose();
        AfterClassChange(dialog, main, theme, log);
    }

    /// <summary>Recomposes an open converted dialog (theme change): vanilla's <c>ComposeGuis</c>, i.e. the patch's prefix.</summary>
    public static void Recompose(GuiDialogCreateCharacter dialog)
    {
        if (dialog.IsOpened())
        {
            TargetMethod?.Invoke(dialog, null);
        }
    }

    /// <summary>
    /// The create dialog must not carry an <c>onBeforeCompose</c> (only subclasses set it: another mod customising the exact type), and
    /// the barber's must be its own constructor hook (Cancel + costline, which we build ourselves). Anything else: vanilla.
    /// </summary>
    private static void EnsureOwnComposeHook(GuiDialogCreateCharacter dialog, bool barber)
    {
        var hook = BeforeComposeField!.GetValue(dialog) as Delegate;
        bool own = barber
            ? hook is not null && ReferenceEquals(hook.Target, dialog) && hook.Method.DeclaringType == typeof(GuiDialogHairStyling)
            : hook is null;
        if (!own)
        {
            throw new InvalidOperationException("onBeforeCompose was replaced (another mod customises the dialog).");
        }
    }

    /// <summary>Vanilla's part loop: shown, allowed parts with their variants filtered by <c>variantCategories</c> / keep-current.</summary>
    private static List<SkinPartModel> CollectParts(GuiDialogCreateCharacter dialog, EntityBehaviorExtraSkinnable skin, bool barber)
    {
        string[] categories = dialog.variantCategories ?? Array.Empty<string>();
        bool keepCurrent = (bool)AllowKeepCurrentProperty!.GetValue(dialog)!;
        Dictionary<string, string>? original = barber ? CurrentSkinField!.GetValue(dialog) as Dictionary<string, string> : null;
        Dictionary<string, int>? prices = barber ? ((GuiDialogHairStyling)dialog).hairStylingCost : null;
        IReadOnlyList<AppliedSkinnablePartVariant> applied = skin.AppliedSkinParts ?? (IReadOnlyList<AppliedSkinnablePartVariant>)Array.Empty<AppliedSkinnablePartVariant>();
        var parts = new List<SkinPartModel>();
        foreach (SkinnablePart part in skin.AvailableSkinParts ?? Array.Empty<SkinnablePart>())
        {
            if (part is null || part.Hidden || !(bool)Call(dialog, AllowedPartMethod!, part.Code)!)
            {
                continue;
            }
            string code = part.Code;
            string? appliedCode = applied.FirstOrDefault(sp => sp.PartCode == code)?.Code;
            SkinnablePartVariant[] variants = (part.Variants ?? Array.Empty<SkinnablePartVariant>())
                .Where(v => categories.Contains(v.Category) || (keepCurrent && v.Code == appliedCode)).ToArray();
            string[] codes = variants.Select(v => v.Code).ToArray();
            bool swatches = part.Type == EnumSkinnableType.Texture && !part.UseDropDown;
            int selected;
            if (swatches)
            {
                // Vanilla: the last matching index, 0 when none matches.
                selected = Math.Max(0, Array.LastIndexOf(codes, appliedCode));
            }
            else
            {
                selected = Math.Max(0, Array.IndexOf(codes, appliedCode));
            }
            parts.Add(new SkinPartModel
            {
                Code = code,
                Label = Lang.Get("skinpart-" + code),
                Description = swatches ? null : Lang.GetIfExists("skinpartdesc-" + code),
                Swatches = swatches,
                Codes = codes,
                Names = swatches
                    ? variants.Select(v => Lang.Get("color-" + v.Code)).ToArray()
                    : variants.Select(v => Lang.Get("skinpart-" + code + "-" + v.Code)).ToArray(),
                Colors = swatches ? variants.Select(v => SwatchColor(v.Color)).ToArray() : Array.Empty<UixColor>(),
                Selected = selected,
                ColumnBreak = part.Colbreak,
                Price = prices is not null && prices.TryGetValue(code, out int price) ? price : 0,
                Original = original is not null && original.TryGetValue(code, out string? was) ? was : null,
            });
        }
        return parts;
    }

    /// <summary>The dialog's handlers for the skin tab / barber (vanilla's private and virtual methods, our re-syncs).</summary>
    private static SkinContent DialogSkinContent(GuiDialogCreateCharacter dialog, ICoreClientAPI capi, EntityBehaviorExtraSkinnable skin,
        List<SkinPartModel> parts, List<SkinPartControls> controls, bool barber)
    {
        void Resync()
        {
            try
            {
                IReadOnlyList<AppliedSkinnablePartVariant> applied = skin.AppliedSkinParts;
                foreach (SkinPartControls c in controls)
                {
                    c.Show(applied?.FirstOrDefault(sp => sp.PartCode == c.Model.Code)?.Code);
                }
            }
            catch (Exception ex)
            {
                VanillaDialogPatchKit.LogElementFailure(CharacterCreationPatch.Name, ex);
            }
        }

        void Pick(SkinPartModel part, int index)
        {
            if (index < 0 || index >= part.Codes.Length)
            {
                return;
            }
            // The virtual overloads: the barber's overrides update its costline.
            if (part.Swatches)
            {
                Call(dialog, ToggleByIndexMethod!, part.Code, index);
            }
            else
            {
                Call(dialog, ToggleByCodeMethod!, part.Code, part.Codes[index]);
            }
            if (barber)
            {
                Resync();
            }
        }

        var modSys = ModSysField!.GetValue(dialog) as CharacterSystem;
        ActionConsumable? randomize = null;
        ActionConsumable? last = null;
        if (modSys is not null)
        {
            randomize = () =>
            {
                Call(dialog, RandomizeMethod!, new Dictionary<string, string>());
                Resync();
                return true;
            };
            if (capi.Settings.String.Exists("lastSkinSelection"))
            {
                last = () =>
                {
                    Call(dialog, RandomizeMethod!, modSys.getPreviousSelection());
                    Resync();
                    return true;
                };
            }
        }

        ActionConsumable confirm = barber
            ? () => (bool)Call(dialog, NextMethod!)!
            : () =>
            {
                // OnNext recomposes (class tab): leave the click handler of the composer it replaces first.
                capi.Event.EnqueueMainThreadTask(() =>
                {
                    if (dialog.IsOpened())
                    {
                        Call(dialog, NextMethod!);
                    }
                }, TaskCode + "-next");
                return true;
            };
        return new SkinContent(parts, Pick, !dialog.charNaked, on => Call(dialog, ToggleDressMethod!, on), confirm, randomize, last,
            barber ? () => dialog.TryClose() : null);
    }

    /// <summary>A tab click: vanilla's <c>onTabClicked</c> (curTab + ComposeGuis), queued: it replaces the composer handling the click.</summary>
    private static void QueueTab(GuiDialogCreateCharacter dialog, ICoreClientAPI capi, int index)
    {
        if (index is not (0 or 1))
        {
            return;
        }
        capi.Event.EnqueueMainThreadTask(() =>
        {
            if (dialog.IsOpened())
            {
                Call(dialog, TabClickedMethod!, index);
            }
        }, TaskCode + "-tab");
    }

    /// <summary>An arrow click on the class tab: vanilla's <c>changeClass</c>, then the theme colours and the counter.</summary>
    private static bool ChangeClass(GuiDialogCreateCharacter dialog, GuiComposer composer, UixTheme theme, int direction, Action<Exception> log)
    {
        Call(dialog, ChangeClassMethod!, direction);
        AfterClassChange(dialog, composer, theme, log);
        return true;
    }

    private static void AfterClassChange(GuiDialogCreateCharacter dialog, GuiComposer composer, UixTheme theme, Action<Exception> log)
    {
        try
        {
            RecolourDescription(composer, theme, CharacterOrigin.Dialog);
            var modSys = ModSysField!.GetValue(dialog) as CharacterSystem;
            int index = ClassIndexField!.GetValue(dialog) is int i ? i : 0;
            if (composer.GetElement(ClassCounterKey) is UixLabel counter)
            {
                counter.Text = UixCharacterCreationLayout.ClassCounter(index, modSys?.characterClasses?.Count ?? 0);
            }
        }
        catch (Exception ex)
        {
            log(ex);
        }
    }

    // ---------- content builders (shared with the showcase) ----------

    /// <summary>
    /// The skin tab: the part columns, the preview well, Show dressed, Randomize / Last selection (when given) and Confirm Skin.
    /// Returns the preview well's bounds (the dialog's <c>insetSlotBounds</c>).
    /// </summary>
    internal static ElementBounds AddSkinTab(GuiComposer composer, ICoreClientAPI capi, UixCharacterCreationGeometry g, CharacterOrigin o,
        SkinContent content, UixTheme theme, List<SkinPartControls>? controls = null)
    {
        AddParts(composer, capi, g.Parts, o, content, theme, badges: false, controls);
        ElementBounds preview = o.Bounds(g.Preview);
        composer.AddUixPanel(preview, key: o.Key(PreviewKey));
        composer.AddUixSwitch(Lang.Get("Show dressed"), content.ShowDressed, content.OnShowDressed, o.Bounds(g.ShowDressed), key: o.Key(ShowDressedKey));
        if (content.OnRandomize is not null)
        {
            composer.AddUixButton(Lang.Get("Randomize"), content.OnRandomize, o.Bounds(g.Randomize), UixButtonVariant.Secondary, key: o.Key(RandomizeKey));
        }
        if (content.OnLastSelection is not null)
        {
            composer.AddUixButton(Lang.Get("Last selection"), content.OnLastSelection, o.Bounds(g.LastSelection), UixButtonVariant.Outline,
                key: o.Key(LastSelectionKey));
        }
        composer.AddUixButton(Lang.Get("Confirm Skin"), content.OnConfirm, o.Bounds(g.ConfirmSkin), UixButtonVariant.Primary, key: o.Key(ConfirmKey));
        return preview;
    }

    /// <summary>
    /// The class tab: the dressed preview well, previous / next arrows around the class name (vanilla key <c>className</c>, a
    /// <see cref="GuiElementDynamicText"/> with a themed font), the counter, the description (vanilla key <c>characterDesc</c>, vanilla
    /// rich text) and Confirm Class. Returns the preview well's bounds (the dialog's <c>insetSlotBounds</c>).
    /// </summary>
    internal static ElementBounds AddClassTab(GuiComposer composer, ICoreClientAPI capi, UixCharacterCreationGeometry g, CharacterOrigin o,
        ClassContent content, UixTheme theme, string className = "", string description = "")
    {
        ElementBounds preview = o.Bounds(g.ClassPreview);
        composer.AddUixPanel(preview, key: o.Key(PreviewKey));
        composer.AddUixButton("", content.OnPrevious, o.Bounds(g.ClassPrev), UixButtonVariant.Secondary, key: o.Key(ClassPrevKey), icon: UixIcon.ChevronLeft);
        composer.AddUixPanel(o.Bounds(g.ClassName), key: o.Key(ClassWellKey));
        float line = (float)Math.Ceiling(UixLabel.LineHeight(UixTextSize.Lg, UixFontWeight.Medium, theme));
        UixRect nameText = g.ClassName with { X = g.ClassName.X + 4f, Width = Math.Max(0f, g.ClassName.Width - 8f),
            Y = g.ClassName.Y + MathF.Floor((g.ClassName.Height - line) * 0.5f), Height = line };
        CairoFont nameFont = UixFonts.Create(theme.Typography, theme.Typography.Sizes.Lg, UixFontWeight.Medium, theme.Colors.Text)
            .WithOrientation(EnumTextOrientation.Center);
        composer.AddDynamicText(className, nameFont, o.Bounds(nameText), o.Key(ClassNameKey));
        composer.AddUixButton("", content.OnNext, o.Bounds(g.ClassNext), UixButtonVariant.Secondary, key: o.Key(ClassNextKey), icon: UixIcon.ChevronRight);
        float xs = (float)Math.Ceiling(UixLabel.LineHeight(UixTextSize.Xs, null, theme));
        UixRect counter = g.ClassCounter with { Y = g.ClassCounter.Y + MathF.Floor((g.ClassCounter.Height - xs) * 0.5f), Height = xs };
        composer.AddUixLabel(content.Counter, o.Bounds(counter), UixTextSize.Xs, null, UixLabelTone.Muted, key: o.Key(ClassCounterKey));

        ElementBounds desc = o.Bounds(g.ClassDescription);
        if (o.Clip)
        {
            composer.BeginClip(desc.ForkBoundingParent());
            composer.AddRichtext(description, CairoFont.WhiteDetailText(), desc, o.Key(CharacterDescKey));
            composer.EndClip();
        }
        else
        {
            composer.AddRichtext(description, CairoFont.WhiteDetailText(), desc, o.Key(CharacterDescKey));
        }
        composer.AddUixButton(Lang.Get("Confirm Class"), content.OnConfirm, o.Bounds(g.ConfirmClass), UixButtonVariant.Primary, key: o.Key(ConfirmKey));
        return preview;
    }

    /// <summary>
    /// The compact barber: the parts with a cost badge each (shown while the part differs from the original), the cost line (vanilla
    /// key <c>costline</c>, vanilla rich text) and its note, the preview well, Show dressed, Cancel and Confirm Skin. Returns the
    /// preview well's bounds (the dialog's <c>insetSlotBounds</c>).
    /// </summary>
    internal static ElementBounds AddBarber(GuiComposer composer, ICoreClientAPI capi, UixBarberGeometry g, CharacterOrigin o, SkinContent content,
        string costText, string note, UixTheme theme, List<SkinPartControls>? controls = null)
    {
        AddParts(composer, capi, g.Parts, o, content, theme, badges: true, controls);
        composer.AddRichtext(costText, CairoFont.WhiteSmallText(), o.Bounds(g.CostLine), o.Key(CostLineKey));
        composer.AddUixLabel(note, o.Bounds(g.CostNote), UixTextSize.Sm, null, UixLabelTone.Muted, key: o.Key(CostNoteKey)); // sm (TY-03)
        ElementBounds preview = o.Bounds(g.Preview);
        composer.AddUixPanel(preview, key: o.Key(PreviewKey));
        composer.AddUixSwitch(Lang.Get("Show dressed"), content.ShowDressed, content.OnShowDressed, o.Bounds(g.ShowDressed), key: o.Key(ShowDressedKey));
        if (content.OnCancel is not null)
        {
            composer.AddUixButton(Lang.Get("general-cancel"), content.OnCancel, o.Bounds(g.Cancel), UixButtonVariant.Outline, key: o.Key(CancelKey));
        }
        composer.AddUixButton(Lang.Get("Confirm Skin"), content.OnConfirm, o.Bounds(g.Confirm), UixButtonVariant.Primary, key: o.Key(ConfirmKey));
        return preview;
    }

    /// <summary>The part rows: label (+ description tooltip, + barber cost badge), then swatches (colour-name tooltip) or an arrow picker.</summary>
    private static void AddParts(GuiComposer composer, ICoreClientAPI capi, IReadOnlyList<UixSkinPartSlot> slots, CharacterOrigin o, SkinContent content,
        UixTheme theme, bool badges, List<SkinPartControls>? controls)
    {
        float ch = ControlHeight(theme);
        int count = Math.Min(slots.Count, content.Parts.Count);
        for (int i = 0; i < count; i++)
        {
            SkinPartModel part = content.Parts[i];
            UixSkinPartSlot slot = slots[i];
            var label = new UixLabel(capi, part.Label, o.Bounds(slot.Label), UixTextSize.Sm, UixFontWeight.Medium);
            composer.AddInteractiveElement(label, o.Key(PartLabelKey(part.Code)));
            if (!string.IsNullOrEmpty(part.Description))
            {
                composer.AddInteractiveElement(new UixTooltip(capi, label, part.Description), o.Key(PartLabelKey(part.Code) + "-tip"));
            }

            UixBadge? badge = null;
            if (badges && part.Price != 0)
            {
                string text = "+" + part.Price;
                (double w, double h) = UixBadge.Measure(text, UixBadgeVariant.Warning, hasIcon: true, theme: theme);
                var at = new UixRect(slot.Label.Right - (float)w, slot.Label.Y + MathF.Floor((slot.Label.Height - (float)h) * 0.5f), (float)w, (float)h);
                badge = new UixBadge(capi, text, o.Bounds(at), UixBadgeVariant.Warning, UixIcon.Settings);
                composer.AddInteractiveElement(badge, o.Key(PartKey(part.Code) + "-cost"));
                badge.Visible = UixCharacterCreationLayout.PartCost(part.Original, part.Codes.ElementAtOrDefault(part.Selected), part.Price) != 0;
            }

            if (part.Swatches)
            {
                var grid = new UixChoiceGrid(capi, o.Bounds(slot.Control), part.Codes.Length, UixCharacterCreationLayout.SwatchCell,
                    UixCharacterCreationLayout.SwatchGap, part.Colors, selectedIndex: part.Selected, onSelected: index => content.OnPick(part, index));
                composer.AddInteractiveElement(grid, o.Key(PartKey(part.Code)));
                var tip = new UixTooltip(capi, grid, "");
                grid.OnHoverChanged = hovered => tip.Text = hovered >= 0 && hovered < part.Names.Length ? part.Names[hovered] : "";
                composer.AddInteractiveElement(tip, o.Key(PartKey(part.Code) + "-tip"));
                controls?.Add(new SkinPartControls(part, grid, null, badge));
                continue;
            }

            (UixRect prev, UixRect select, UixRect next) = UixCharacterCreationLayout.PickerParts(slot.Control, ch);
            UixSelect? picker = null;
            ActionConsumable Step(int delta) => () =>
            {
                if (picker is not null)
                {
                    int to = UixCharacterCreationLayout.Step(picker.SelectedIndex, delta, picker.Options.Count);
                    if (to >= 0 && to != picker.SelectedIndex)
                    {
                        picker.Select(to, notify: true);
                    }
                }
                return true;
            };
            composer.AddUixButton("", Step(-1), o.Bounds(prev), UixButtonVariant.Secondary, key: o.Key(PartKey(part.Code) + "-prev"), icon: UixIcon.ChevronLeft);
            UixSelectOption[] options = part.Names.Select(n => new UixSelectOption(n)).ToArray();
            composer.AddUixSelect(o.Bounds(select), options, part.Selected, index => content.OnPick(part, index), key: o.Key(PartKey(part.Code)));
            picker = composer.GetUixSelect(o.Key(PartKey(part.Code)));
            composer.AddUixButton("", Step(1), o.Bounds(next), UixButtonVariant.Secondary, key: o.Key(PartKey(part.Code) + "-next"), icon: UixIcon.ChevronRight);
            controls?.Add(new SkinPartControls(part, null, picker, badge));
        }
    }

    /// <summary>
    /// Maps vanilla's VTML colours in the class description (trait green / red, flavour blue) to the theme
    /// (<see cref="UixVtmlColors"/>) and re-renders it. Vanilla rewrites the text on every class change: call after each one.
    /// </summary>
    internal static void RecolourDescription(GuiComposer composer, UixTheme theme, CharacterOrigin o)
    {
        if (composer.GetElement(o.Key(CharacterDescKey)) is GuiElementRichtext rich && RecolourComponents(rich, theme))
        {
            rich.RecomposeText();
        }
    }

    /// <summary>Maps the vanilla VTML colours of the rich text's components to the theme; true when any changed (re-render it).</summary>
    internal static bool RecolourComponents(GuiElementRichtext rich, UixTheme theme)
    {
        bool changed = false;
        foreach (RichTextComponentBase component in rich.Components ?? Array.Empty<RichTextComponentBase>())
        {
            if (component is RichTextComponent { Font: { } font } text && UixVtmlColors.Map(font.Color, theme) is { } mapped)
            {
                text.Font = font.Clone().WithColor(mapped);
                changed = true;
            }
        }
        return changed;
    }

    // ---------- helpers ----------

    public static float ControlHeight(UixTheme theme) => UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height;

    /// <summary>
    /// The buttons and the Show dressed switch measured at the drawn font (the player's UI font weight included): the layout grows its
    /// design widths to them (<see cref="UixRowFit"/>) instead of ellipsizing the labels. Main thread (Cairo).
    /// </summary>
    public static UixCharacterCreationLabelWidths LabelWidths(UixTheme theme)
    {
        float Button(string key) => (float)UixButton.MeasureWidth(Lang.Get(key), null, UixButtonSize.Md, theme);
        float showDressed = (float)UixToggle.Measure(UixFormMetrics.SwitchWidth, UixFormMetrics.SwitchHeight, Lang.Get("Show dressed"), null, theme).Width;
        return new UixCharacterCreationLabelWidths(Button("Randomize"), Button("Last selection"), Button("Confirm Skin"), Button("Confirm Class"),
            Button("Cancel"), showDressed);
    }

    public static float LabelHeight(UixTheme theme) => (float)Math.Ceiling(UixLabel.LineHeight(UixTextSize.Sm, UixFontWeight.Medium, theme));

    /// <summary>The underline tab strip height (theme tab height + the 1 px rail).</summary>
    public static float TabStripHeight(UixTheme theme) => UixNavigationStyles.TabHeight(UixTabsVariant.Underline, theme) + 1f;

    /// <summary>The barber note (BetterUIX lang key, English fallback).</summary>
    public static string BarberNote()
        => UixSettingsPages.L("barber-note", "Unchanged parts are free. Closing without confirming restores your old look.");

    /// <summary>Unscaled height of the wrapped barber note in the part column.</summary>
    public static float NoteHeight(string note, UixTheme theme)
        => (float)Math.Ceiling(UixLabel.Measure(note, UixTextSize.Sm, null, UixCharacterCreationLayout.ColumnWidth, theme).Height);

    /// <summary>A variant colour (vanilla ARGB int, <c>ColorUtil.ToRGBADoubles</c>) as an opaque swatch.</summary>
    private static UixColor SwatchColor(int argb)
    {
        double[] c = ColorUtil.ToRGBADoubles(argb);
        return new UixColor((float)c[0], (float)c[1], (float)c[2], 1f);
    }

    private static void Tesselate(EntityPlayer entity) => (entity.Properties?.Client?.Renderer as EntityShapeRenderer)?.TesselateShape();

    /// <summary>Invokes a vanilla (possibly private or virtual: virtual dispatch) method, rethrowing the method's own exception.</summary>
    private static object? Call(object target, MethodInfo method, params object?[] args)
    {
        try
        {
            return method.Invoke(target, args);
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            throw;
        }
    }
}
