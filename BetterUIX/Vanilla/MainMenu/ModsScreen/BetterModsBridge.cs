using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;
using Vintagestory.Common;

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>How a BetterMods card button is drawn (BetterMods' <c>ModCardButtonStyle</c>, read by name).</summary>
internal enum ModsCardButtonKind
{
    Button,
    Info,
    Warning,
    WarningButton,
    DisabledButton,
}

/// <summary>
/// One BetterMods card button as BetterUIX sees it: its label, look, whether it acts, and its action (BetterMods' own). <paramref name="Icon"/>:
/// BetterMods' <c>ModCardButton.Icon</c> mapped by <see cref="UixModCardIconButtons.Map"/> (null = a text button, also for an icon
/// BetterUIX does not know, or with <see cref="UixVanillaUiConfig.RestyleBetterModsIconButtons"/> off); <paramref name="Tooltip"/>: the
/// plain text of its <c>Tooltip</c> (null = none). <paramref name="ActionKind"/>, <paramref name="Busy"/>, <paramref name="UpdateVersion"/>:
/// BetterMods' optional language-free data (<c>ModCardButton.Kind</c> / <c>Busy</c> / <c>UpdateVersion</c>; null / false = unknown, the
/// label decides).
/// </summary>
internal sealed record ModsCardButton(string Label, ModsCardButtonKind Kind, bool Clickable, Action? OnClick, UixModCardIconLook? Icon = null,
    string? Tooltip = null, UixModCardActionKind? ActionKind = null, bool Busy = false, string? UpdateVersion = null)
{
    /// <summary>Drawn as a button (BetterMods' IsFramed) rather than bare text.</summary>
    public bool IsFramed => Kind is ModsCardButtonKind.Button or ModsCardButtonKind.WarningButton or ModsCardButtonKind.DisabledButton;

    /// <summary>Drawn by BetterUIX as an icon button (<see cref="Icon"/>).</summary>
    public bool IsIcon => Icon is not null;
}

/// <summary>A card button as BetterMods placed it on the card (surface-local px), with the label it drew (possibly elided).</summary>
internal sealed record ModsPlacedButton(ModsCardButton Button, string Text, double X, double Width);

/// <summary>
/// Reflection access to BetterMods (FEAT-0063 restyle; BetterUIX never references BetterMods' dll). Built once per activation by
/// <see cref="TryCreate"/>, which checks <see cref="UixModsScreenContract"/> first: any miss returns null and the restyle patches
/// nothing. Every call is guarded by its caller (the patches catch and fall back to BetterMods' look).
/// </summary>
internal sealed class BetterModsBridge
{
    private readonly System.Func<bool> cardsEnabled;
    private readonly Action<ImageSurface, BitmapRef, int, int, int, int> drawIcon;
    private readonly System.Func<GuiElementModCell, Context, CairoFont, string, double, double, double, EnumTextOrientation, double> drawTitle;
    private readonly System.Func<GuiElementModCell, Context, CairoFont, string, double, double, double, EnumTextOrientation, double> drawDetail;
    private readonly object cardStates;
    private readonly MethodInfo statesTryGetValue;
    private readonly MethodInfo layout;
    private readonly System.Func<GuiElementModCell, int, int, bool> isOverControl;
    private readonly PropertyInfo buttonLabel;
    private readonly PropertyInfo buttonStyle;
    private readonly PropertyInfo buttonClickable;
    private readonly PropertyInfo buttonOnClick;
    private readonly PropertyInfo? buttonIcon;
    private readonly PropertyInfo? buttonTooltip;
    private readonly PropertyInfo? buttonActionKind;
    private readonly PropertyInfo? buttonBusy;
    private readonly PropertyInfo? buttonUpdateVersion;
    private readonly PropertyInfo? updateButtonInstalls;
    private readonly MethodInfo tryGetVersionZone;
    private readonly System.Func<ModCellEntry, bool> hasVersionPicker;
    private readonly MethodInfo groupFor;
    private readonly MethodInfo openVersionMenu;
    private readonly System.Func<GuiScreenMods, bool> popupOpen;
    private readonly System.Func<string?> viewedProfileId;
    private readonly System.Func<bool> clickConsumed;
    private readonly MethodInfo tryGetTabRect;
    private readonly PropertyInfo profiles;
    private readonly PropertyInfo activeProfile;
    private readonly FieldInfo profileId;
    private readonly FieldInfo profileName;

    private readonly ConditionalWeakTable<Type, FieldInfo?[]> placedFields = new();
    private readonly ConditionalWeakTable<Type, FieldInfo?> stateButtonFields = new();

    private BetterModsBridge(Resolver r, bool iconButtons)
    {
        cardsEnabled = r.StaticGetter<bool>(UixModsScreenContract.ModIconGate, "Enabled");
        drawIcon = r.Method(UixModsScreenContract.ModIconGate, "DrawIcon")
            .CreateDelegate<Action<ImageSurface, BitmapRef, int, int, int, int>>();
        drawTitle = r.Method(UixModsScreenContract.ModIconGate, "DrawTitle")
            .CreateDelegate<System.Func<GuiElementModCell, Context, CairoFont, string, double, double, double, EnumTextOrientation, double>>();
        drawDetail = r.Method(UixModsScreenContract.ModIconGate, "DrawDetail")
            .CreateDelegate<System.Func<GuiElementModCell, Context, CairoFont, string, double, double, double, EnumTextOrientation, double>>();
        FieldInfo states = r.Field(UixModsScreenContract.ModCard, "States");
        cardStates = states.GetValue(null) ?? throw new MissingMemberException(UixModsScreenContract.ModCard, "States");
        statesTryGetValue = cardStates.GetType().GetMethod("TryGetValue")
            ?? throw new MissingMethodException(cardStates.GetType().Name, "TryGetValue");
        layout = r.Method(UixModsScreenContract.ModCard, "Layout");
        if (!typeof(IList).IsAssignableFrom(layout.ReturnType))
        {
            throw new MissingMethodException(UixModsScreenContract.ModCard, "Layout (list result)");
        }
        isOverControl = r.Method(UixModsScreenContract.ModCard, "IsOverControl").CreateDelegate<System.Func<GuiElementModCell, int, int, bool>>();
        Type buttonType = r.Type(UixModsScreenContract.ModCardButton);
        buttonLabel = r.Property(buttonType, "Label");
        buttonStyle = r.Property(buttonType, "Style");
        buttonClickable = r.Property(buttonType, "Clickable");
        buttonOnClick = r.Property(buttonType, "OnClick");
        // Optional (not part of the contract): BetterMods 1.2.15+ draws some card buttons as a glyph (ModCardButton.Icon, enum ModCardIcon read
        // by name) with their own hover text (Tooltip). Missing, or RestyleBetterModsIconButtons off = every button is a text button as before.
        if (iconButtons)
        {
            buttonIcon = OptionalProperty(buttonType, UixModsScreenContract.ModCardButtonIcon);
            buttonTooltip = buttonIcon is null ? null : OptionalProperty(buttonType, UixModsScreenContract.ModCardButtonTooltip);
        }
        // Optional (not part of the contract): BetterMods 1.2.15+ translates its texts and says what they mean without a language. Missing =
        // the English texts decide, as before.
        buttonActionKind = OptionalProperty(buttonType, UixModsScreenContract.ModCardButtonActionKind);
        buttonBusy = OptionalProperty(buttonType, UixModsScreenContract.ModCardButtonBusy);
        buttonUpdateVersion = OptionalProperty(buttonType, UixModsScreenContract.ModCardButtonUpdateVersion);
        updateButtonInstalls = OptionalProperty(r.Type(UixModsScreenContract.ModsScreenProfileUi), UixModsScreenContract.UpdateButtonInstalls);
        tryGetVersionZone = r.Method(UixModsScreenContract.ModCellLayout, "TryGetVersionZone");
        hasVersionPicker = r.Method(UixModsScreenContract.ModCellLayout, "HasVersionPicker").CreateDelegate<System.Func<ModCellEntry, bool>>();
        groupFor = r.Method(UixModsScreenContract.ModsScreenProfileUi, "GroupFor");
        openVersionMenu = r.Method(UixModsScreenContract.ModsScreenProfileUi, "OpenVersionMenu");
        popupOpen = r.Method(UixModsScreenContract.ModsScreenProfileUi, "PopupOpen").CreateDelegate<System.Func<GuiScreenMods, bool>>();
        viewedProfileId = r.StaticGetter<string?>(UixModsScreenContract.ModsScreenProfileUi, "ViewedProfileId");
        TabsKey = r.Const(UixModsScreenContract.ModsScreenProfileUi, "TabsElementKey");
        NoticeKey = r.Const(UixModsScreenContract.ModsScreenProfileUi, "NoticeKey");
        SelfNoticeKey = r.Const(UixModsScreenContract.ModsScreenProfileUi, "SelfNoticeKey");
        ApplyButtonKey = r.Const(UixModsScreenContract.ModsScreenProfileUi, "ApplyButtonKey");
        UpdateButtonKey = r.Const(UixModsScreenContract.ModsScreenProfileUi, "UpdateButtonKey");
        clickConsumed = r.StaticGetter<bool>(UixModsScreenContract.PopupClickGate, "ClickConsumed");
        ProfileTabsType = r.Type(UixModsScreenContract.ProfileTabs);
        TabsRender = r.Method(UixModsScreenContract.ProfileTabs, "RenderInteractiveElements");
        tryGetTabRect = r.Method(UixModsScreenContract.ProfileTabs, "TryGetTabRect");
        TooltipType = r.Type(UixModsScreenContract.CardTooltip);
        TooltipRender = r.Method(UixModsScreenContract.CardTooltip, "RenderInteractiveElements");
        // Optional (not part of the contract): BetterMods 1.2.x decides its card tooltip in a private HoveredText() and registers the
        // element under its ElementKey const. Missing on another build = visibility unknown (CardTooltipShowing returns null).
        tooltipHoveredText = OptionalMethod(TooltipType, "HoveredText");
        tooltipKey = OptionalConst(TooltipType, "ElementKey");
        // Optional (not part of the contract): BetterMods 1.2.8+ puts its own close X on the Mods screen (both arrangements) and says so
        // through NativeModManagerLayout.CloseKey / HasOwnClose(object). Missing (1.2.7 and older) = no own close: BetterUIX adds its own.
        Type? native = OptionalType(BetterModsNativeLayout.TypeName);
        CloseKey = native is null ? null : OptionalConst(native, "CloseKey");
        if (native?.GetMethod("HasOwnClose", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(object) }, null) is { } hasOwn
            && hasOwn.ReturnType == typeof(bool))
        {
            hasOwnClose = hasOwn.CreateDelegate<System.Func<object, bool>>();
        }
        CloseButtonType = OptionalType(CloseButtonTypeName);
        profiles = r.Property(r.Type(UixModsScreenContract.ProfileStore), "Profiles");
        activeProfile = r.Property(r.Type(UixModsScreenContract.ProfileStore), "ActiveProfile");
        profileId = r.Field(UixModsScreenContract.ModProfile, "Id");
        profileName = r.Field(UixModsScreenContract.ModProfile, "Name");
        Version = r.AssemblyVersion;
    }

    /// <summary>BetterMods' assembly version (log only).</summary>
    public string Version { get; }

    /// <summary>The profile tab strip's element key (<c>bettermods-profiletabs</c>); present = BetterMods decorated the screen.</summary>
    public string TabsKey { get; }

    /// <summary>BetterMods' notice slot key (read-only / shortcut / restart / other-version notice).</summary>
    public string NoticeKey { get; }

    /// <summary>BetterMods' own restart notice key.</summary>
    public string SelfNoticeKey { get; }

    /// <summary>The Apply Profile button key.</summary>
    public string ApplyButtonKey { get; }

    /// <summary>The update header button key.</summary>
    public string UpdateButtonKey { get; }

    /// <summary>Whether the update header button installs updates ("Update all"); null when BetterMods does not say (its text decides then).</summary>
    public bool? UpdateButtonInstalls
    {
        get
        {
            try
            {
                return updateButtonInstalls?.GetValue(null) as bool?;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }

    /// <summary>BetterMods' profile tab strip element type.</summary>
    public Type ProfileTabsType { get; }

    /// <summary>Its render method (patched for the active-profile dot).</summary>
    public MethodInfo TabsRender { get; }

    /// <summary>BetterMods' card tooltip element type.</summary>
    public Type TooltipType { get; }

    /// <summary>Its render method (prefix hides it while the detail pane shows).</summary>
    public MethodInfo TooltipRender { get; }

    private readonly MethodInfo? tooltipHoveredText;
    private readonly string? tooltipKey;

    /// <summary>
    /// Whether BetterMods' card tooltip shows this frame (its own decision: a hovered card with hover text, not over a card control,
    /// not suppressed); null when that cannot be read (member missing, element not found, call failed).
    /// </summary>
    public bool? CardTooltipShowing(GuiScreenMods screen)
    {
        if (tooltipHoveredText is null || tooltipKey is null)
        {
            return null;
        }
        try
        {
            GuiElement? element = screen.ElementComposer?.GetElement(tooltipKey);
            if (element is null || !TooltipType.IsInstanceOfType(element))
            {
                return null;
            }
            return !string.IsNullOrEmpty(tooltipHoveredText.Invoke(element, null) as string);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>BetterMods' <c>ModCardButton.Icon</c> was found and icon buttons are on: card buttons may carry an <see cref="ModsCardButton.Icon"/>.</summary>
    public bool IconButtonsResolved => buttonIcon is not null;

    /// <summary>BetterMods' <c>ModCardButton.Tooltip</c> was found too (the icon buttons' hover texts).</summary>
    public bool ButtonTooltipsResolved => buttonTooltip is not null;

    /// <summary>BetterMods' close X element type (optional, BetterMods 1.2.8+).</summary>
    public const string CloseButtonTypeName = "BetterMods.Gui.GuiElementCloseButton";

    private readonly System.Func<object, bool>? hasOwnClose;

    /// <summary>BetterMods' <c>NativeModManagerLayout.HasOwnClose(object)</c> was found.</summary>
    public bool HasOwnCloseResolved => hasOwnClose is not null;

    /// <summary>The element key of BetterMods' own Mods-screen close X (<c>"bettermods-close"</c>); null on BetterMods without it.</summary>
    public string? CloseKey { get; }

    /// <summary>BetterMods' close X element type; null on BetterMods without it.</summary>
    public Type? CloseButtonType { get; }

    /// <summary>
    /// BetterMods put its own close X on <paramref name="composer"/> (<c>NativeModManagerLayout.HasOwnClose</c>, either arrangement);
    /// false without the member, for any other composer, or when the call fails.
    /// </summary>
    public bool HasOwnClose(GuiComposer? composer)
    {
        if (composer is null || hasOwnClose is null)
        {
            return false;
        }
        try
        {
            return hasOwnClose(composer);
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>BetterMods' own close X on <paramref name="composer"/> (its key and type), or null (none, or BetterMods without it).</summary>
    public GuiElement? OwnClose(GuiComposer? composer)
    {
        if (composer is null || CloseKey is null || CloseButtonType is null || !HasOwnClose(composer))
        {
            return null;
        }
        try
        {
            return composer.GetElement(CloseKey) is { } element && CloseButtonType.IsInstanceOfType(element) ? element : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static Type? OptionalType(string name)
    {
        try
        {
            return AccessTools.TypeByName(name);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static PropertyInfo? OptionalProperty(Type type, string name)
    {
        try
        {
            return AccessTools.Property(type, name) is { CanRead: true } p ? p : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static MethodInfo? OptionalMethod(Type type, string name)
    {
        try
        {
            return AccessTools.Method(type, name, Type.EmptyTypes);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static string? OptionalConst(Type type, string name)
    {
        try
        {
            return AccessTools.Field(type, name)?.GetRawConstantValue() as string;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Checks the contract and resolves every member; null (logged with every miss) when BetterMods is not the expected build. Never
    /// throws.
    /// </summary>
    /// <param name="logger">The client log.</param>
    /// <param name="iconButtons"><see cref="UixVanillaUiConfig.RestyleBetterModsIconButtons"/>: read BetterMods' optional icon / tooltip members.</param>
    public static BetterModsBridge? TryCreate(ILogger logger, bool iconButtons)
    {
        try
        {
            var resolver = new Resolver();
            IReadOnlyList<string> missing = UixModsScreenContract.Missing(resolver.Exists);
            if (missing.Count > 0)
            {
                logger.Warning("[BetterUIX] Mods screen restyle: BetterMods does not match the expected build (missing {0}); keeping BetterMods' look.",
                    string.Join(", ", missing));
                return null;
            }
            return new BetterModsBridge(resolver, iconButtons);
        }
        catch (Exception ex)
        {
            logger.Warning("[BetterUIX] Mods screen restyle: could not read BetterMods' Mods screen; keeping BetterMods' look: {0}", ex.Message);
            return null;
        }
    }

    /// <summary>True when BetterMods' card layout is in place (all its cell IL edits landed); false = vanilla rows, BetterUIX stays off them.</summary>
    public bool CardsEnabled => cardsEnabled();

    public void DrawIcon(ImageSurface surface, BitmapRef bitmap, int x, int y, int w, int h) => drawIcon(surface, bitmap, x, y, w, h);

    public double DrawTitle(GuiElementModCell cell, Context ctx, CairoFont font, string text)
        => drawTitle(cell, ctx, font, text, 0, 0, 0, EnumTextOrientation.Left);

    public double DrawDetail(GuiElementModCell cell, Context ctx, CairoFont font, string text)
        => drawDetail(cell, ctx, font, text, 0, 0, 0, EnumTextOrientation.Left);

    public bool IsOverControl(GuiElementModCell cell, int mouseX, int mouseY) => isOverControl(cell, mouseX, mouseY);

    public bool HasVersionPicker(ModCellEntry cell) => hasVersionPicker(cell);

    public bool PopupOpen(GuiScreenMods screen) => popupOpen(screen);

    public bool ClickConsumed => clickConsumed();

    /// <summary>The picker trigger in absolute screen px (the rect BetterMods paints and hit-tests); false without a picker.</summary>
    public bool TryGetVersionZone(GuiElementModCell cell, out double x, out double y, out double w, out double h)
    {
        object?[] args = { cell, 0.0, 0.0, 0.0, 0.0 };
        bool ok = tryGetVersionZone.Invoke(null, args) is true;
        x = (double)args[1]!;
        y = (double)args[2]!;
        w = (double)args[3]!;
        h = (double)args[4]!;
        return ok;
    }

    /// <summary>The card's buttons as BetterMods placed them (empty without a button row), and the row band (top -1 when none).</summary>
    public IReadOnlyList<ModsPlacedButton> PlacedButtons(GuiElementModCell cell, out double rowTop, out double rowHeight)
    {
        object?[] args = { cell, 0.0, 0.0 };
        IList? list = layout.Invoke(null, args) as IList;
        rowTop = (double)args[1]!;
        rowHeight = (double)args[2]!;
        var result = new List<ModsPlacedButton>();
        if (list is null)
        {
            return result;
        }
        foreach (object? item in list)
        {
            if (item is null)
            {
                continue;
            }
            FieldInfo?[] f = placedFields.GetValue(item.GetType(), t => new[]
            {
                AccessTools.Field(t, "Button"), AccessTools.Field(t, "Text"), AccessTools.Field(t, "X"), AccessTools.Field(t, "Width"),
            });
            if (f.Any(x => x is null) || ToButton(f[0]!.GetValue(item)) is not { } button)
            {
                continue;
            }
            result.Add(new ModsPlacedButton(button, f[1]!.GetValue(item) as string ?? button.Label, (double)f[2]!.GetValue(item)!,
                (double)f[3]!.GetValue(item)!));
        }
        return result;
    }

    /// <summary>Every button BetterMods added to the card (in add order, none dropped), for the detail pane.</summary>
    public IReadOnlyList<ModsCardButton> Buttons(ModCellEntry cell)
    {
        var result = new List<ModsCardButton>();
        object?[] args = { cell, null };
        if (statesTryGetValue.Invoke(cardStates, args) is not true || args[1] is not { } state)
        {
            return result;
        }
        FieldInfo? field = stateButtonFields.GetValue(state.GetType(), t => AccessTools.Field(t, "Buttons"));
        if (field?.GetValue(state) is not IEnumerable buttons)
        {
            return result;
        }
        foreach (object? item in buttons)
        {
            if (ToButton(item) is { } button)
            {
                result.Add(button);
            }
        }
        return result;
    }

    /// <summary>BetterMods' version group of a mod (null when it is not profile-managed).</summary>
    public object? GroupFor(ModContainer? mod) => mod is null ? null : groupFor.Invoke(null, new object?[] { mod });

    /// <summary>Opens BetterMods' version picker for the card (anchored to the card, like a click on its trigger).</summary>
    public bool OpenVersionMenu(GuiScreenMods screen, GuiElementModCell cell)
    {
        if (!HasVersionPicker(cell.cell) || GroupFor(cell.cell?.Mod) is not { } group)
        {
            return false;
        }
        openVersionMenu.Invoke(null, new[] { screen, cell, group });
        return true;
    }

    /// <summary>The tab's rect in absolute screen px (BetterMods' TryGetTabRect).</summary>
    public bool TryGetTabRect(object tabs, int index, out double x, out double y, out double w, out double h)
    {
        object?[] args = { index, 0.0, 0.0, 0.0, 0.0 };
        bool ok = tryGetTabRect.Invoke(tabs, args) is true;
        x = (double)args[1]!;
        y = (double)args[2]!;
        w = (double)args[3]!;
        h = (double)args[4]!;
        return ok;
    }

    /// <summary>Index of the active profile in BetterMods' profile list (= its tab index), or -1.</summary>
    public int ActiveProfileIndex()
    {
        object? active = activeProfile.GetValue(null);
        if (active is null || profiles.GetValue(null) is not IList list)
        {
            return -1;
        }
        string? id = profileId.GetValue(active) as string;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] is { } p && string.Equals(profileId.GetValue(p) as string, id, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>Id of the profile shown on the screen (null when unknown).</summary>
    public string? ViewedProfileId() => viewedProfileId();

    /// <summary>Id of the applied (active) profile (null when unknown).</summary>
    public string? ActiveProfileId()
        => activeProfile.GetValue(null) is { } active ? profileId.GetValue(active) as string : null;

    /// <summary>BetterMods' profiles (this game version's), in tab order.</summary>
    public IReadOnlyList<(string Id, string Name)> ProfileList()
    {
        var result = new List<(string, string)>();
        if (profiles.GetValue(null) is not IList list)
        {
            return result;
        }
        foreach (object? p in list)
        {
            if (p is not null)
            {
                result.Add((profileId.GetValue(p) as string ?? "", profileName.GetValue(p) as string ?? ""));
            }
        }
        return result;
    }

    /// <summary>Name of the profile shown on the screen (null when unknown).</summary>
    public string? ViewedProfileName()
    {
        string? id = viewedProfileId();
        if (id is null || profiles.GetValue(null) is not IList list)
        {
            return null;
        }
        foreach (object? p in list)
        {
            if (p is not null && string.Equals(profileId.GetValue(p) as string, id, StringComparison.Ordinal))
            {
                return profileName.GetValue(p) as string;
            }
        }
        return null;
    }

    private ModsCardButton? ToButton(object? item)
    {
        if (item is null)
        {
            return null;
        }
        string label = buttonLabel.GetValue(item) as string ?? "";
        ModsCardButtonKind kind = Enum.TryParse(buttonStyle.GetValue(item)?.ToString(), out ModsCardButtonKind k) ? k : ModsCardButtonKind.Button;
        bool clickable = buttonClickable.GetValue(item) is true;
        Action? onClick = buttonOnClick.GetValue(item) as Action;
        UixModCardIconLook? icon = null;
        string? tooltip = null;
        if (buttonIcon is not null)
        {
            try
            {
                icon = UixModCardIconButtons.Map(buttonIcon.GetValue(item)?.ToString());
                tooltip = UixModCardIconButtons.TooltipText(buttonTooltip?.GetValue(item) as string);
            }
            catch (Exception)
            {
                // A member that changed under us: this button stays a text button.
                icon = null;
                tooltip = null;
            }
        }
        UixModCardActionKind? actionKind = null;
        bool busy = false;
        string? updateVersion = null;
        try
        {
            actionKind = buttonActionKind?.GetValue(item) is Enum value ? UixModCardActions.MapKind(value.ToString()) : null;
            busy = buttonBusy?.GetValue(item) is true;
            updateVersion = buttonUpdateVersion?.GetValue(item) as string;
        }
        catch (Exception)
        {
            // A member that changed under us: what was read stays, the label decides the rest.
        }
        return label.Length == 0 && icon is null
            ? null
            : new ModsCardButton(label, kind, clickable, onClick, icon, tooltip, actionKind, busy, updateVersion);
    }

    /// <summary>Name-based member lookup over the loaded BetterMods assembly.</summary>
    private sealed class Resolver
    {
        private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        private readonly Dictionary<string, Type?> types = new(StringComparer.Ordinal);

        public string AssemblyVersion
        {
            get
            {
                Assembly? asm = Type(UixModsScreenContract.ModCard).Assembly;
                return asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                    ?? asm.GetName().Version?.ToString() ?? "?";
            }
        }

        public bool Exists(string typeName, string member)
        {
            Type? t = TryType(typeName);
            return t is not null && t.GetMember(member, All).Length > 0;
        }

        public Type Type(string name) => TryType(name) ?? throw new TypeLoadException(name);

        public MethodInfo Method(string type, string name)
        {
            Type t = Type(type);
            MethodInfo[] candidates = t.GetMethods(All | BindingFlags.DeclaredOnly).Where(m => m.Name == name).ToArray();
            return candidates.Length == 1 ? candidates[0] : throw new MissingMethodException(type, name);
        }

        public FieldInfo Field(string type, string name)
            => Type(type).GetField(name, All) ?? throw new MissingFieldException(type, name);

        public PropertyInfo Property(Type type, string name)
            => type.GetProperty(name, All) ?? throw new MissingMemberException(type.FullName, name);

        public System.Func<T> StaticGetter<T>(string type, string name)
        {
            MethodInfo getter = Property(Type(type), name).GetGetMethod(nonPublic: true) ?? throw new MissingMethodException(type, name);
            return getter.CreateDelegate<System.Func<T>>();
        }

        public string Const(string type, string name)
            => Field(type, name).GetValue(null) as string ?? throw new MissingFieldException(type, name);

        private Type? TryType(string name)
        {
            if (!types.TryGetValue(name, out Type? t))
            {
                t = AccessTools.TypeByName(name);
                types[name] = t;
            }
            return t;
        }
    }
}
