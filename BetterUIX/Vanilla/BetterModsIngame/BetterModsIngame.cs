using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using BetterUIX.Compat;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla.MainMenu.ModsScreen;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.Client.Gui;

namespace BetterUIX.Vanilla;

/// <summary>
/// BetterMods' three big windows in a world: Mod Profiles (<c>GuiDialogModProfiles</c>, native and classic layout), the mod browser
/// (<c>GuiDialogModDbBrowser</c>) and the config editor (<c>GuiDialogConfigEditor</c>). The global restyles already paint their vanilla
/// parts (window, title bar, buttons, wells, scrollbars, fields); this paints what BetterMods draws itself. PAINT ONLY: BetterMods'
/// elements, bounds, texts, input and handlers stay. A key each (<see cref="UixVanillaUiConfig.RestyleBetterModsProfilesDialog"/>,
/// <see cref="UixVanillaUiConfig.RestyleBetterModsBrowserDialog"/>, <see cref="UixVanillaUiConfig.RestyleBetterModsConfigDialog"/>).
/// <para>
/// How: a PREFIX on <c>GuiComposer.Compose</c> reads a window just before it is baked (also when a theme change composes it again), found
/// by its <c>DialogName</c> and read by element types and keys, never by text. An unexpected arrangement switches that window's restyle
/// off for the session (logged once), so all of it looks as BetterMods draws it. BetterMods' own elements bake into textures of theirs;
/// POSTFIXES bake the same geometry again in the theme's look, so nothing BetterMods or another mod does there is skipped.
/// </para>
/// <para>
/// The main menu's Mods screen patches some of the same methods. Those patches act only on elements that screen marked, these only on
/// elements of a session (<see cref="Session"/>: not the menu's API, and a running <see cref="VanillaUiHost"/>). Leaving the world removes
/// exactly this host's patches. A BetterMods without a type or member (<see cref="UixBetterModsIngameContract"/>): nothing is patched for
/// that window, and nothing is logged above debug level.
/// </para>
/// </summary>
internal static partial class BetterModsIngame
{
    public const string ProfilesName = "BetterMods profiles dialog";
    public const string PopupsName = "BetterMods profiles dialog menus";
    public const string BrowserName = "BetterMods browser dialog";
    public const string ConfigName = "BetterMods config dialog";

    private static readonly System.Func<UixVanillaUiConfig, bool> ProfilesOn = static c => c.RestyleBetterModsProfilesDialog;
    private static readonly System.Func<UixVanillaUiConfig, bool> BrowserOn = static c => c.RestyleBetterModsBrowserDialog;
    private static readonly System.Func<UixVanillaUiConfig, bool> ConfigOn = static c => c.RestyleBetterModsConfigDialog;

    private static readonly Type[] ComposeArgs = { typeof(Context), typeof(ImageSurface) };

    private static AccessTools.FieldRef<GuiComposer, Dictionary<string, GuiElement>>? staticElements;
    private static AccessTools.FieldRef<GuiComposer, Dictionary<string, GuiElement>>? interactiveElements;
    private static AccessTools.FieldRef<GuiElement, ICoreClientAPI>? elementApi;

    /// <summary>BetterMods' assembly, once one of its windows is patched.</summary>
    private static Assembly? bettermods;

    /// <summary>What BetterMods' own font of a text says; asked once, because after a theme change that font still has the old colour.</summary>
    private sealed record TextLook(UixBetterModsTextRole Role, CairoFont Font);

    private static readonly ConditionalWeakTable<GuiElement, TextLook> Texts = new();

    /// <summary>What was changed on a window's elements; taken back before its next bake (for good when the restyle goes off).</summary>
    private static readonly ConditionalWeakTable<GuiComposer, ComposerUndo> Undos = new();

    /// <summary>BetterMods' methods whose drawing a prefix here replaces.</summary>
    private static readonly List<MethodBase> Replaced = new();

    private static readonly UixBypassedHookLog SkippedHooks = new();
    private static bool skippedReported;

    /// <summary>Patches the windows whose key is on and that the loaded BetterMods has. Call before a window can be built.</summary>
    public static void Register(VanillaUiHost host, UixVanillaUiConfig config)
    {
        if (!ModCompat.IsActive(BetterModsSettingsApi.ModId))
        {
            return;
        }
        if (config.RestyleBetterModsProfilesDialog && Has(host, ProfilesName, UixBetterModsIngameContract.ProfilesMembers)
            && host.TryPatchMany(ProfilesName, (harmony, _) => Patcher.Run(harmony, ApplyProfiles))
            && Has(host, PopupsName, UixBetterModsIngameContract.PopupMembers))
        {
            host.TryPatchMany(PopupsName, (harmony, _) => Patcher.Run(harmony, ApplyPopups));
        }
        if (config.RestyleBetterModsBrowserDialog && Has(host, BrowserName, UixBetterModsIngameContract.BrowserMembers))
        {
            host.TryPatchMany(BrowserName, (harmony, _) => Patcher.Run(harmony, ApplyBrowser));
        }
        if (config.RestyleBetterModsConfigDialog && Has(host, ConfigName, UixBetterModsIngameContract.ConfigMembers))
        {
            host.TryPatchMany(ConfigName, (harmony, _) => Patcher.Run(harmony, ApplyConfig));
        }
    }

    /// <summary>Whether the loaded BetterMods has everything a window's restyle reads (else it keeps its look, without a message).</summary>
    private static bool Has(VanillaUiHost host, string name, IReadOnlyList<(string Type, string Member)> members)
    {
        IReadOnlyList<string> missing = UixBetterModsPopupContract.Missing(members, BetterModsPopups.MemberExists);
        if (missing.Count == 0)
        {
            return true;
        }
        host.Logger.VerboseDebug("[BetterUIX] {0}: this BetterMods has no {1}; it keeps its look.", name, string.Join(", ", missing));
        return false;
    }

    // ---------- patching ----------

    /// <summary>Applies one window's patches and removes them again when one fails.</summary>
    internal sealed class Patcher
    {
        private static readonly string[] AfterBetterMods = { MainMenuModsFeature.BetterModsHarmonyId };

        private readonly Harmony harmony;
        private readonly List<(MethodBase Method, MethodInfo Patch)> applied = new();

        private Patcher(Harmony harmony) => this.harmony = harmony;

        public static IReadOnlyList<MethodBase> Run(Harmony harmony, Action<Patcher> apply)
        {
            var patcher = new Patcher(harmony);
            try
            {
                staticElements ??= AccessTools.FieldRefAccess<GuiComposer, Dictionary<string, GuiElement>>("staticElements");
                interactiveElements ??= AccessTools.FieldRefAccess<GuiComposer, Dictionary<string, GuiElement>>("interactiveElements");
                elementApi ??= AccessTools.FieldRefAccess<GuiElement, ICoreClientAPI>("api");
                apply(patcher);
                return patcher.applied.Select(a => a.Method).Distinct().ToList();
            }
            catch
            {
                BetterModsPatcher.Unpatch(harmony, patcher.applied);
                throw;
            }
        }

        public void Patch(MethodBase method, string? prefix = null, string? postfix = null, string? finalizer = null)
            => harmony.Patch(method, Own(method, prefix), Own(method, postfix), finalizer: Own(method, finalizer));

        /// <summary>A prefix that skips the original: it runs after every other mod's, and <see cref="ReportSkippedHooks"/> covers it.</summary>
        public void Replace(MethodBase method, string prefix)
        {
            HarmonyMethod own = Own(method, prefix)!;
            own.priority = Priority.Last;
            harmony.Patch(method, own);
            Replaced.Add(method);
        }

        private HarmonyMethod? Own(MethodBase method, string? name)
        {
            if (name is null)
            {
                return null;
            }
            MethodInfo own = AccessTools.DeclaredMethod(typeof(BetterModsIngame), name) ?? throw new MissingMethodException(nameof(BetterModsIngame), name);
            applied.Add((method, own));
            return new HarmonyMethod(own) { after = AfterBetterMods };
        }
    }

    /// <summary>
    /// Once per session, never throws: names the mods whose patches on what <see cref="Patcher.Replace"/> skips do not run (transpilers of the methods
    /// themselves, and any patch on BetterMods' own methods they call).
    /// </summary>
    private static void ReportSkippedHooks()
    {
        if (skippedReported)
        {
            return;
        }
        skippedReported = true;
        try
        {
            VanillaBypassedHooks.Report(VanillaUiHost.Current?.Logger, SkippedHooks, "BetterUIX's look of BetterMods' Mod Profiles window",
                $"Set \"{UixVanillaUiConfigJson.RestyleBetterModsProfilesDialogKey}\": false in {VanillaUiConfig.FileName} for BetterMods' own look", Skipped());
        }
        catch (Exception ex)
        {
            // Only a message is lost (another mod's patch may leave a body that cannot be read); the window's look does not depend on it.
            VanillaUiHost.Current?.Logger.VerboseDebug("[BetterUIX] {0}: the patches it bypasses could not be listed: {1}", ProfilesName, ex);
        }
    }

    private static IEnumerable<VanillaSkippedMethod> Skipped()
    {
        var seen = new HashSet<MethodBase>(Replaced);
        foreach (MethodBase replaced in Replaced)
        {
            yield return new VanillaSkippedMethod(replaced, BodyOnly: true);
            foreach (MethodBase callee in PatchProcessor.ReadMethodBody(replaced).Select(i => i.Value).OfType<MethodBase>())
            {
                if (callee.DeclaringType == replaced.DeclaringType && seen.Add(callee))
                {
                    yield return new VanillaSkippedMethod(callee);
                }
            }
        }
    }

    private static MethodInfo ComposerCompose() => Method(typeof(GuiComposer), nameof(GuiComposer.Compose), typeof(bool));

    private static Type TypeOf(string name)
    {
        Type type = AccessTools.TypeByName(name) ?? throw new TypeLoadException(name);
        bettermods = type.Assembly;
        return type;
    }

    private static MethodInfo Method(Type type, string name, params Type[] args)
        => AccessTools.DeclaredMethod(type, name, args) ?? throw new MissingMethodException(type.Name, name);

    /// <summary>The one method called <paramref name="name"/> that <paramref name="type"/> declares.</summary>
    private static MethodInfo Method(string type, string name)
        => AccessTools.DeclaredMethod(TypeOf(type), name) ?? throw new MissingMethodException(type, name);

    private static AccessTools.FieldRef<object, T> Field<T>(string type, string name)
        => AccessTools.FieldRefAccess<object, T>(AccessTools.DeclaredField(TypeOf(type), name) ?? throw new MissingFieldException(type, name));

    // ---------- gates ----------

    /// <summary>The runtime when the window called <paramref name="name"/> is painted and <paramref name="api"/> is a session's API.</summary>
    private static UixRuntime? Session(string name, System.Func<UixVanillaUiConfig, bool> enabled, ICoreClientAPI? api)
        => api is null or MainMenuAPI ? null : LegacyRestyle.Runtime(name, enabled);

    /// <summary><see cref="Session"/> for an element of Mod Profiles.</summary>
    private static UixRuntime? InProfiles(GuiElement element) => Session(ProfilesName, ProfilesOn, elementApi?.Invoke(element));

    /// <summary>
    /// The window looks as BetterMods draws it from now on (logged once); open ones are composed again on the next tick, which takes back
    /// what <see cref="Decorate"/> changed.
    /// </summary>
    private static void Fail(string name, Exception ex)
    {
        LegacyRestyle.Fail(name, ex);
        LegacyRestyle.RecomposeHolding(static element => element.GetType().Assembly == bettermods);
    }

    /// <summary>
    /// Runs <paramref name="decorate"/> on the composer called <paramref name="dialogName"/>, just before it bakes; false from it means not
    /// arranged as expected. What an earlier bake changed is taken back first: a window whose restyle went off is BetterMods' own again.
    /// </summary>
    private static void Decorate(string name, System.Func<UixVanillaUiConfig, bool> enabled, GuiComposer composer, string? dialogName,
        System.Func<GuiComposer, UixTheme, ComposerUndo, bool> decorate)
    {
        if (composer.Composed || dialogName is null || !string.Equals(composer.DialogName, dialogName, StringComparison.Ordinal))
        {
            return;
        }
        var undo = new ComposerUndo();
        try
        {
            if (Undos.TryGetValue(composer, out ComposerUndo? before))
            {
                Undos.Remove(composer);
                before.Run();
            }
            if (Session(name, enabled, composer.Api) is not { } runtime)
            {
                return;
            }
            if (decorate(composer, runtime.Theme, undo))
            {
                Undos.AddOrUpdate(composer, undo);
                return;
            }
            undo.Run();
            LegacyRestyle.Fail(name, new InvalidOperationException("BetterMods' window is not arranged as expected"));
        }
        catch (Exception ex)
        {
            undo.Run();
            LegacyRestyle.Fail(name, ex);
        }
    }

    // ---------- shared looks ----------

    /// <summary>The window's buttons: <paramref name="primary"/> primary, the others outline.</summary>
    private static void Buttons(IEnumerable<KeyValuePair<string, GuiElement>> elements, string? primary, ComposerUndo undo)
    {
        foreach ((string key, GuiElement element) in elements)
        {
            if (element is GuiElementTextButton button)
            {
                undo.Add(() => LegacyTextButtonPatch.SetClass(button, null));
                LegacyTextButtonPatch.SetClass(button,
                    UixButtonStyles.ClassName(key == primary ? UixButtonVariant.Primary : UixButtonVariant.Outline));
            }
        }
    }

    /// <summary>What a text (exactly the game's static or dynamic text) says, from BetterMods' font; Plain for any other element.</summary>
    private static UixBetterModsTextRole RoleOf(GuiElement element)
    {
        if (element is not GuiElementTextBase { Font: { } font }
            || (element.GetType() != typeof(GuiElementStaticText) && element.GetType() != typeof(GuiElementDynamicText)))
        {
            return UixBetterModsTextRole.Plain;
        }
        if (Texts.TryGetValue(element, out TextLook? seen) && ReferenceEquals(seen.Font, font))
        {
            return seen.Role;
        }
        UixBetterModsTextRole role = UixBetterModsTexts.RoleOf(font.UnscaledFontsize, font.Color, GuiStyle.SmallishFontSize,
            GuiStyle.DialogDefaultTextColor, GuiStyle.SuccessTextColor, GuiStyle.WarningTextColor, GuiStyle.ErrorTextColor);
        Texts.AddOrUpdate(element, new TextLook(role, font));
        return role;
    }

    /// <summary>Gives a text its role's theme colour, a heading also the heading font when that fits its width.</summary>
    private static void Text(GuiElement element, UixTheme theme, ComposerUndo undo)
    {
        UixBetterModsTextRole role = RoleOf(element);
        if (UixBetterModsTexts.Color(theme, role) is not { } color || element is not GuiElementTextBase text)
        {
            return;
        }
        CairoFont font = text.Font;
        CairoFont look = font.Clone().WithColor(color.ToDoubles());
        if (role == UixBetterModsTextRole.Heading)
        {
            CairoFont heading = ModsPaint.Font(theme, (float)font.UnscaledFontsize, theme.Typography.HeadingWeight, color);
            heading.Orientation = font.Orientation;
            heading.LineHeightMultiplier = font.LineHeightMultiplier;
            if (ModsPaint.Width(heading, text.GetText()) <= GuiElement.scaled(element.Bounds.fixedWidth))
            {
                look = heading;
            }
        }
        undo.Add(() =>
        {
            // BetterMods may have given the text another font since; that one stays.
            if (ReferenceEquals(text.Font, look))
            {
                text.Font = font;
            }
        });
        text.Font = look;
    }

    /// <summary>
    /// Draws a texture of whole px and puts it into <paramref name="texture"/>. <paramref name="finish"/> may change its pixels (B, G, R, A,
    /// premultiplied) before that.
    /// </summary>
    private static void Bake(ICoreClientAPI api, int width, int height, ref LoadedTexture texture, Action<Context> paint, Action<byte[]>? finish = null)
    {
        using var surface = new ImageSurface(Format.Argb32, Math.Max(1, width), Math.Max(1, height));
        using (var ctx = new Context(surface))
        {
            paint(ctx);
        }
        if (finish is not null)
        {
            byte[] pixels = Pixels(surface);
            finish(pixels);
            Marshal.Copy(pixels, 0, surface.DataPtr, pixels.Length);
            surface.MarkDirty();
        }
        TextureUpload.Upload(api, surface, ref texture);
    }

    /// <summary>A copy of a surface's pixels.</summary>
    private static byte[] Pixels(ImageSurface surface)
    {
        surface.Flush();
        byte[] pixels = new byte[surface.Stride * surface.Height];
        Marshal.Copy(surface.DataPtr, pixels, 0, pixels.Length);
        return pixels;
    }

    private static UixVisual Look(string className, UixTheme theme) => UixStyleRegistry.Resolve(className, theme).Normal;

    /// <summary>The text colour of a visual with its opacity.</summary>
    private static UixColor Ink(in UixVisual v) => v.TextColor.MultiplyAlpha(Math.Clamp(v.Opacity, 0f, 1f));

    /// <summary>Forgets what was read from BetterMods and frees the textures (host disposal).</summary>
    public static void Reset()
    {
        Texts.Clear();
        Undos.Clear();
        ResetProfiles();
        ResetCells();
        ResetBrowser();
        Replaced.Clear();
        skippedReported = false;
        bettermods = null;
    }
}
