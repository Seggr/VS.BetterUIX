using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Tests.Vanilla.CrashRepro;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The mod side of the BetterMods restyle against the installed game: every private member and every method of vanilla's controls it relies
/// on is there, one missing control does not cost the others, a failed restyle is taken back, and the license dialog follows a theme
/// change. Loads the built mod dll; patches vanilla's controls for a moment, hence the collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class BetterModsRestyleGameTests
{
    private const BindingFlags Static = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    private const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private const string HarmonyId = "betteruix.tests.bettermods-restyle";
    private const string ModsScreen = "BetterUIX.Vanilla.MainMenu.ModsScreen.";
    private static readonly Type[] Compose = { typeof(Context), typeof(ImageSurface) };

    private static readonly Lazy<(Assembly Mod, Assembly Game, Assembly Harmony)> Loaded = new(() =>
    {
        var context = new MainMenuApiGuardTests.GameLoadContext(MainMenuApiGuardTests.GameDir);
        Assembly game = context.LoadFromAssemblyPath(MainMenuApiGuardTests.GameLibPath);
        return (context.LoadModForPatching(), game, context.LoadFromAssemblyName(new AssemblyName("0Harmony")));
    });

    private static Type Mod(string name) => Loaded.Value.Mod.GetType(name, throwOnError: true)!;

    private static object? Call(Type type, string method, params object?[] args)
        => (type.GetMethod(method, Static) ?? throw new MissingMethodException(type.Name, method)).Invoke(null, args);

    // ---------- vanilla members ----------

    public static IEnumerable<object[]> Fields()
    {
        yield return new object[] { typeof(GuiElementSlider), "handleTexture", typeof(LoadedTexture) };
        yield return new object[] { typeof(GuiElementSlider), "sliderFillTexture", typeof(LoadedTexture) };
        yield return new object[] { typeof(GuiElementSlider), "restingTextTexture", typeof(LoadedTexture) };
        yield return new object[] { typeof(GuiElementSlider), "textElemResting", typeof(GuiElementStaticText) };
        yield return new object[] { typeof(GuiElementSlider), "currentValue", typeof(int) };
        yield return new object[] { typeof(GuiElementSlider), "minValue", typeof(int) };
        yield return new object[] { typeof(GuiElementSlider), "maxValue", typeof(int) };
        yield return new object[] { typeof(GuiElementTextButton), "normalTexture", typeof(LoadedTexture) };
        yield return new object[] { typeof(GuiElementTextButton), "hoverTexture", typeof(LoadedTexture) };
        yield return new object[] { typeof(GuiElementTextButton), "activeTexture", typeof(LoadedTexture) };
        yield return new object[] { typeof(GuiElementTextButton), "disabledTexture", typeof(LoadedTexture) };
        yield return new object[] { typeof(GuiElement), "api", typeof(ICoreClientAPI) };
        yield return new object[] { typeof(GuiComposer), "staticElements", typeof(Dictionary<string, GuiElement>) };
        yield return new object[] { typeof(GuiComposer), "interactiveElements", typeof(Dictionary<string, GuiElement>) };
    }

    [GameInstalledTheory]
    [MemberData(nameof(Fields))]
    public void VanillaField_IsThere(Type type, string field, Type fieldType)
        => Assert.Equal(fieldType, type.GetField(field, Instance)?.FieldType);

    public static IEnumerable<object[]> Targets()
    {
        yield return new object[] { typeof(GuiElementSwitch), "ComposeElements", Compose };
        yield return new object[] { typeof(GuiElementSlider), "ComposeElements", Compose };
        yield return new object[] { typeof(GuiElementSlider), "RenderInteractiveElements", new[] { typeof(float) } };
        yield return new object[] { typeof(GuiElementSlider), "ComposeFillTexture", Type.EmptyTypes };
        yield return new object[] { typeof(GuiElementSlider), "ComposeRestingTextElement", Type.EmptyTypes };
        yield return new object[] { typeof(GuiElementDropDown), "ComposeElements", Compose };
        yield return new object[] { typeof(GuiElementNumberInput), "ComposeTextElements", Compose };
        yield return new object[] { typeof(GuiElementTextInput), "ComposeTextElements", Compose };
        yield return new object[] { typeof(GuiElementTextButton), "ComposeElements", Compose };
        yield return new object[] { typeof(GuiElementTextButton), "RenderInteractiveElements", new[] { typeof(float) } };
        yield return new object[] { typeof(GuiElementDialogBackground), "ComposeElements", Compose };
        yield return new object[] { typeof(GuiElementInset), "ComposeElements", Compose };
        yield return new object[] { typeof(GuiElementScrollbar), "ComposeElements", Compose };
        yield return new object[] { typeof(GuiElementScrollbar), "RecomposeHandle", Type.EmptyTypes };
        yield return new object[] { typeof(GuiElementScrollbar), "RenderInteractiveElements", new[] { typeof(float) } };
    }

    [GameInstalledTheory]
    [MemberData(nameof(Targets))]
    public void PatchTarget_IsDeclaredThere(Type type, string method, Type[] parameters)
        => Assert.Equal(typeof(void), type.GetMethod(method, Instance | BindingFlags.DeclaredOnly, null, parameters, null)?.ReturnType);

    [GameInstalledFact]
    public void PatchTarget_ScreenRender_IsThere()
        => Assert.NotNull(Loaded.Value.Game.GetType("GuiScreen", throwOnError: true)!
            .GetMethod("RenderToDefaultFramebuffer", Instance | BindingFlags.DeclaredOnly, null, new[] { typeof(float) }, null));

    /// <summary>
    /// A patch parameter "___name" is the private field "name" of the patched type, and Harmony refuses the patch without it. The patched
    /// type is the type of <c>__instance</c> or one below it, so the field must exist on that one already.
    /// </summary>
    [GameInstalledTheory]
    [InlineData("BetterModsControls", 10)]
    [InlineData("BetterModsPopups", 2)]
    [InlineData("BetterModsWindows", 1)]
    [InlineData("ModsScreenPatch", 4)]
    public void InjectedFields_AreThere(string type, int atLeast)
    {
        const string prefix = "___";
        int checkedFields = 0;
        foreach (MethodInfo patch in Mod(ModsScreen + type).GetMethods(Static | BindingFlags.DeclaredOnly))
        {
            Type? patched = patch.GetParameters().FirstOrDefault(p => p.Name == "__instance")?.ParameterType;
            foreach (ParameterInfo parameter in patch.GetParameters().Where(p => p.Name!.StartsWith(prefix, StringComparison.Ordinal)))
            {
                Assert.True(patched is not null, $"{type}.{patch.Name} takes {parameter.Name} but no __instance");
                Type expected = parameter.ParameterType.IsByRef ? parameter.ParameterType.GetElementType()! : parameter.ParameterType;
                Assert.True(FieldOf(patched!, parameter.Name![prefix.Length..])?.FieldType == expected,
                    $"{patched!.Name} has no field {parameter.Name![prefix.Length..]} of type {expected.Name} ({type}.{patch.Name})");
                checkedFields++;
            }
        }
        Assert.True(checkedFields >= atLeast, $"{type}: only {checkedFields} injected fields found");
    }

    /// <summary>
    /// The three big windows in a world inject private fields of BetterMods, which is not there in a test. Every one of them must be in the
    /// list that is checked before patching (or be a field of the game's own list menu), else an older BetterMods costs a warning.
    /// </summary>
    [GameInstalledFact]
    public void IngameWindows_InjectedFields_AreInTheContract()
    {
        const string prefix = "___";
        HashSet<string> known = UixBetterModsIngameContract.ProfilesMembers.Concat(UixBetterModsIngameContract.PopupMembers)
            .Concat(UixBetterModsIngameContract.BrowserMembers).Select(m => m.Member).ToHashSet(StringComparer.Ordinal);
        string[] injected = Mod("BetterUIX.Vanilla.BetterModsIngame").GetMethods(Static | BindingFlags.DeclaredOnly)
            .SelectMany(m => m.GetParameters()).Select(p => p.Name!).Where(n => n.StartsWith(prefix, StringComparison.Ordinal))
            .Select(n => n[prefix.Length..]).Distinct().ToArray();
        Assert.True(injected.Length >= 30, $"only {injected.Length} injected fields found");
        Assert.All(injected, name => Assert.True(known.Contains(name) || FieldOf(typeof(GuiElementListMenu), name) is not null, name));
    }

    /// <summary>What the rows and cards of Mod Profiles read from the game's mod cell.</summary>
    [GameInstalledTheory]
    [InlineData("modcellTexture", "LoadedTexture")]
    [InlineData("warningIcon", "IAsset")]
    [InlineData("leftHighlightTextureId", "Int32")]
    [InlineData("rightHighlightTextureId", "Int32")]
    [InlineData("switchOnTextureId", "Int32")]
    public void ModCell_FieldsAreThere(string field, string type)
        => Assert.Equal(type, FieldOf(Loaded.Value.Game.GetType("Vintagestory.Client.NoObf.GuiElementModCell", throwOnError: true)!, field)?.FieldType.Name);

    /// <summary>A private field of a base type is not listed on the type itself.</summary>
    private static FieldInfo? FieldOf(Type type, string name)
    {
        for (Type? t = type; t is not null; t = t.BaseType)
        {
            if (t.GetField(name, Instance | BindingFlags.DeclaredOnly) is { } field)
            {
                return field;
            }
        }
        return null;
    }

    // ---------- patching ----------

    private sealed class RecordingLogger : LoggerBase
    {
        public List<string> Warnings { get; } = new();

        protected override void LogImpl(EnumLogType logType, string format, params object[] args)
        {
            if (logType == EnumLogType.Warning)
            {
                Warnings.Add(args is { Length: > 0 } ? string.Format(format, args) : format);
            }
        }
    }

    private static object NewHarmony() => Activator.CreateInstance(Loaded.Value.Harmony.GetType("HarmonyLib.Harmony", throwOnError: true)!, HarmonyId)!;

    /// <summary>How many patches of <see cref="HarmonyId"/> are on <paramref name="original"/>.</summary>
    private static int OwnPatches(MethodBase original)
    {
        object? info = Call(Loaded.Value.Harmony.GetType("HarmonyLib.Harmony", throwOnError: true)!, "GetPatchInfo", original);
        return info is null ? 0 : new[] { "Prefixes", "Postfixes", "Transpilers", "Finalizers" }
            .SelectMany(kind => ((IEnumerable)info.GetType().GetField(kind)!.GetValue(info)!).Cast<object>())
            .Count(patch => (string?)patch.GetType().GetField("owner")!.GetValue(patch) == HarmonyId);
    }

    private static MethodInfo Target(Type type, string method, params Type[] parameters)
        => type.GetMethod(method, Instance | BindingFlags.DeclaredOnly, null, parameters, null) ?? throw new MissingMethodException(type.Name, method);

    /// <summary>The real thing: the fields resolve, every control gets its patches, nothing is logged, and nothing is left afterwards.</summary>
    [GameInstalledFact]
    public void Controls_AllPatched_WithoutAWarning()
    {
        Type screen = Mod(ModsScreen + "ModsScreenPatch");
        var logger = new RecordingLogger();
        var applied = new List<(MethodBase Original, MethodInfo Patch)>();
        object harmony = NewHarmony();
        MethodBase[] targets = Targets().Select(t => (MethodBase)Target((Type)t[0], (string)t[1], (Type[])t[2]))
            .Where(t => t.DeclaringType != typeof(GuiElementTextInput)) // patched by the question screens themselves
            .ToArray();
        try
        {
            Assert.True((bool)Call(screen, "ResolveFields", logger)!, string.Join(" | ", logger.Warnings));
            Call(screen, "ApplyShared", harmony, Target(typeof(GuiElementDialogBackground), "ComposeElements", Compose),
                Target(typeof(GuiElementInset), "ComposeElements", Compose), Target(typeof(GuiElementTextButton), "ComposeElements", Compose),
                Target(typeof(GuiElementScrollbar), "ComposeElements", Compose), Target(typeof(GuiElementScrollbar), "RecomposeHandle"),
                Target(typeof(GuiElementScrollbar), "RenderInteractiveElements", typeof(float)));
            Call(Mod(ModsScreen + "BetterModsControls"), "Apply", harmony, logger, applied);

            Assert.Empty(logger.Warnings);
            Assert.All(targets, t => Assert.True(OwnPatches(t) > 0, $"{t.DeclaringType!.Name}.{t.Name} is not patched"));
        }
        finally
        {
            Call(Mod(ModsScreen + "BetterModsPatcher"), "Unpatch", harmony, applied);
            Call(screen, "Reset");
        }
        Assert.All(targets, t => Assert.Equal(0, OwnPatches(t)));
    }

    /// <summary>A control that cannot be patched loses only its own look.</summary>
    [GameInstalledFact]
    public void OneControlFails_OnlyItsOwnPatchesGo()
    {
        Type controls = Mod(ModsScreen + "BetterModsControls");
        MethodInfo dropDown = Target(typeof(GuiElementDropDown), "ComposeElements", Compose);
        MethodInfo number = Target(typeof(GuiElementNumberInput), "ComposeTextElements", Compose);
        MethodInfo postfix = controls.GetMethod("ScratchDispose", Static)!;
        var logger = new RecordingLogger();
        var applied = new List<(MethodBase Original, MethodInfo Patch)>();
        object harmony = NewHarmony();
        MethodInfo patch = controls.GetMethods(Static).Single(m => m.Name == "Patch");
        MethodInfo prefixed = controls.GetMethod("ScratchComposePrefix", Static)!;
        bool Try(string name, MethodInfo original, bool fail) => (bool)Call(controls, "TryControl", harmony, logger, applied, name,
            (Action<List<(MethodBase Original, MethodInfo Patch)>>)(own =>
            {
                patch.Invoke(null, new object?[] { harmony, own, original, prefixed.Name, postfix.Name, null });
                if (fail)
                {
                    throw new MissingFieldException("GuiElementDropDown", "gone");
                }
            }))!;
        try
        {
            Assert.False(Try("drop-downs", dropDown, fail: true));
            Assert.Empty(applied);
            Assert.Equal(0, OwnPatches(dropDown));
            Assert.Contains("drop-downs", Assert.Single(logger.Warnings));

            Assert.True(Try("number fields", number, fail: false));
            Assert.Equal(2, applied.Count);
            Assert.Equal(2, OwnPatches(number));
            Assert.Single(logger.Warnings);
        }
        finally
        {
            Call(Mod(ModsScreen + "BetterModsPatcher"), "Unpatch", harmony, applied);
        }
        Assert.Equal(0, OwnPatches(number));
    }

    // ---------- taking a failed restyle back ----------

    private static ElementBounds Bounds() => ElementBounds.Fixed(0, 0, 100, 20);

    [GameInstalledFact]
    public void ComposerUndo_TakesEverythingBack_AlsoPastAStepThatFails()
    {
        CrashReproHost.EnsureNativeCairo();
        ICoreClientAPI capi = FakeClientApi.Create();
        Type undoType = Mod(ModsScreen + "ComposerUndo");
        Type state = Mod(ModsScreen + "ModsScreenState");
        object undo = Activator.CreateInstance(undoType)!;
        void Do(string method, Type[] types, params object?[] args) => undoType.GetMethod(method, Instance, null, types, null)!.Invoke(undo, args);
        bool Marked(object element) => (bool)Call(state, "IsMarked", element)!;
        object? Look(object element) => Call(state, "LookOf", element);

        CairoFont before = CairoFont.WhiteSmallText();
        var text = new GuiElementStaticText(capi, "a", EnumTextOrientation.Left, Bounds(), before);
        var inset = new GuiElementInset(capi, Bounds(), 3, 0.8f);
        var order = new List<int>();
        Do("Mark", new[] { typeof(object) }, text);
        Type options = Mod(ModsScreen + "ElementLookOptions");
        Do("MarkStyled", new[] { typeof(object), typeof(string), typeof(float?), options }, inset, "bettermods.body", null, Enum.ToObject(options, 0));
        Do("SetFont", new[] { typeof(GuiElementTextBase), typeof(CairoFont) }, text, CairoFont.WhiteMediumText());
        Do("SetFont", new[] { typeof(GuiElementTextBase), typeof(CairoFont) }, text, CairoFont.WhiteDetailText());
        Do("Add", new[] { typeof(Action) }, (Action)(() => order.Add(1)));
        Do("Add", new[] { typeof(Action) }, (Action)(() => throw new InvalidOperationException("a step")));
        Do("Add", new[] { typeof(Action) }, (Action)(() => order.Add(2)));
        Assert.True(Marked(text) && Marked(inset));
        Assert.NotNull(Look(inset));
        Assert.NotSame(before, text.Font);

        MethodInfo run = undoType.GetMethod("Run", Instance)!;
        Assert.Equal("a step", Assert.IsType<InvalidOperationException>(run.Invoke(undo, null)).Message);

        Assert.Equal(new[] { 2, 1 }, order);
        Assert.False(Marked(text) || Marked(inset));
        Assert.Null(Look(inset));
        Assert.Same(before, text.Font);
        Assert.Null(run.Invoke(undo, null)); // nothing left to do
        Assert.Equal(2, order.Count);
    }

    // ---------- license dialog and another theme ----------

    private static double[] Muted(string preset) => UixThemePresets.Get(preset).Theme.Colors.TextMuted.ToDoubles();

    private static double[] Warning(string preset) => UixBetterModsStyles.ToneColor(UixThemePresets.Get(preset).Theme, UixBetterModsTone.Warning).ToDoubles();

    /// <summary>
    /// The page number and the notice copy their colours into their fonts. For another theme they are coloured again, also the notice, which
    /// then no longer has the game's warning colour; the license text itself is never touched.
    /// </summary>
    [GameInstalledFact]
    public void LicenseTexts_FollowAnotherTheme()
    {
        CrashReproHost.EnsureNativeCairo();
        ICoreClientAPI capi = FakeClientApi.Create();
        string first = UixThemePresets.Ids.First();
        string second = UixThemePresets.Ids.First(id => !Muted(id).SequenceEqual(Muted(first)) && !Warning(id).SequenceEqual(Warning(first)));

        // The constructor needs the game's loaded languages; only the font matters here.
        static RichTextComponent Component(double[] color)
        {
            var component = (RichTextComponent)RuntimeHelpers.GetUninitializedObject(typeof(RichTextComponent));
            component.Font = CairoFont.WhiteSmallText().WithColor(color);
            return component;
        }
        GuiElementRichtext Rich(params RichTextComponentBase[] components) => new(capi, components, Bounds());
        var page = new GuiElementStaticText(capi, "Page 1 of 2", EnumTextOrientation.Left, Bounds(), CairoFont.WhiteSmallText());
        RichTextComponent notice = Component(GuiStyle.WarningTextColor);
        RichTextComponent plain = Component(GuiStyle.DialogDefaultTextColor);
        RichTextComponent quoted = Component(GuiStyle.WarningTextColor);
        GuiElementRichtext body = Rich(quoted);
        GuiElement[] statics = { page };
        GuiElement[] interactive = { Rich(plain, notice), body };

        Type dialogs = Mod("BetterUIX.Vanilla.BetterModsDialogs");
        foreach (string preset in new[] { first, second })
        {
            Assert.True((bool)Call(dialogs, "LicenseTexts", statics, interactive, body, ThemeOf(preset))!);
            Assert.Equal(Muted(preset), page.Font.Color);
            Assert.Equal(Warning(preset), notice.Font.Color);
            Assert.Equal(GuiStyle.DialogDefaultTextColor, plain.Font.Color);
            Assert.Equal(GuiStyle.WarningTextColor, quoted.Font.Color);
        }
        Assert.False((bool)Call(dialogs, "LicenseTexts", Array.Empty<GuiElement>(), new GuiElement[] { body }, body, ThemeOf(first))!);
    }

    /// <summary>A preset as the mod's own type: it compiles the Controls sources in, so its types are not the test's.</summary>
    private static object ThemeOf(string preset)
    {
        object definition = Mod(typeof(UixThemePresets).FullName!).GetMethod("Get", Static, null, new[] { typeof(string) }, null)!.Invoke(null, new object[] { preset })!;
        return definition.GetType().GetProperty("Theme")!.GetValue(definition)!;
    }
}
