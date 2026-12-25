using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Tests.Vanilla.CrashRepro;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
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
            .SelectMany(m => m.GetParameters()).Select(p => p.Name ?? "") // the closure of a local function has no name
            .Where(n => n.StartsWith(prefix, StringComparison.Ordinal))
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

    /// <summary>An interface of the game whose members answer what a function says, by method name (else null / default).</summary>
    public class Fake : DispatchProxy
    {
        private System.Func<string, object?[], object?> answer = (_, _) => null;

        public static T Create<T>(System.Func<string, object?[], object?> answer) where T : class
        {
            T proxy = Create<T, Fake>();
            ((Fake)(object)proxy).answer = answer;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            Type type = targetMethod!.ReturnType;
            return answer(targetMethod.Name, args ?? Array.Empty<object?>())
                ?? (type == typeof(void) || !type.IsValueType ? null : Activator.CreateInstance(type));
        }
    }

    /// <summary>Takes a press like a scrollbar handle: whatever comes after it in the composer is not told.</summary>
    private sealed class PressTaker : GuiElement
    {
        public PressTaker(ICoreClientAPI capi, ElementBounds bounds) : base(capi, bounds)
        {
        }
    }

    private static GuiComposer Composer(ICoreClientAPI capi)
    {
        ElementBounds bounds = ElementBounds.Fixed(0, 0, 300, 100);
        bounds.ParentBounds = ElementBounds.Empty;
        return (GuiComposer)typeof(GuiComposer).GetConstructor(Instance, null, new[] { typeof(ICoreClientAPI), typeof(ElementBounds), typeof(string) }, null)!
            .Invoke(new object[] { capi, bounds, "test" });
    }

    private static KeyValuePair<string, GuiElement>[] Elements(GuiComposer composer, string field)
        => ((Dictionary<string, GuiElement>)typeof(GuiComposer).GetField(field, Instance)!.GetValue(composer)!).ToArray();

    /// <summary>The elements BetterUIX adds to a window's title row: gone after a failed restyle, dictionaries and bounds as before.</summary>
    [GameInstalledFact]
    public void AddedElements_AreTakenBack()
    {
        ICoreClientAPI capi = FakeClientApi.Create();
        Type windows = Mod(ModsScreen + "BetterModsWindows");
        // Without BetterMods this only resolves the composer's fields.
        Call(windows, "Apply", NewHarmony(), new RecordingLogger(), new List<MethodBase>());
        GuiComposer composer = Composer(capi);
        ElementBounds row = ElementBounds.Fixed(10, 10, 280, 80);
        composer.BeginChildElements(row).AddStaticElement(new PressTaker(capi, Bounds()), "static").AddInteractiveElement(new PressTaker(capi, Bounds()), "button")
            .EndChildElements();
        (KeyValuePair<string, GuiElement>[] Statics, KeyValuePair<string, GuiElement>[] Interactive, ElementBounds[] Own, ElementBounds[] Row) Now()
            => (Elements(composer, "staticElements"), Elements(composer, "interactiveElements"), composer.Bounds.ChildBounds.ToArray(), row.ChildBounds.ToArray());
        var before = Now();

        object undo = Activator.CreateInstance(Mod(ModsScreen + "ComposerUndo"))!;
        var line = new PressTaker(capi, Bounds());
        var close = (GuiElement)Activator.CreateInstance(Mod(ModsScreen + "BetterModsCloseButton"), capi, Bounds(), Screen())!;
        Call(windows, "AddToRow", composer, line, "test-line", row, undo);
        Call(windows, "AddToRow", composer, close, "test-close", row, undo);
        var added = Now();
        Assert.Equal(before.Statics.Length + 2, added.Statics.Length);
        Assert.Same(close, Assert.Single(added.Interactive.Except(before.Interactive)).Value);
        Assert.Equal(before.Own, added.Own);
        Assert.Equal(before.Row.Concat(new[] { line.Bounds, close.Bounds }), added.Row);
        Assert.Same(row, close.Bounds.ParentBounds);

        Assert.Null(undo.GetType().GetMethod("Run", Instance)!.Invoke(undo, null));
        var after = Now();
        Assert.Equal(before.Statics, after.Statics);
        Assert.Equal(before.Interactive, after.Interactive);
        Assert.Equal(before.Own, after.Own);
        Assert.Equal(before.Row, after.Row);
    }

    // ---------- close X ----------

    private static readonly Lazy<Type> CountingScreen = new(() =>
    {
        // GuiScreen comes from the game's own load context, so a subclass can only be made there.
        Type screen = Loaded.Value.Game.GetType("GuiScreen", throwOnError: true)!;
        using AssemblyLoadContext.ContextualReflectionScope scope = AssemblyLoadContext.EnterContextualReflection(Loaded.Value.Game);
        TypeBuilder type = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("CountingScreen"), AssemblyBuilderAccess.Run)
            .DefineDynamicModule("CountingScreen").DefineType("CountingScreen", TypeAttributes.Public, screen);
        FieldBuilder closed = type.DefineField("Closed", typeof(int), FieldAttributes.Public);
        ILGenerator il = type.DefineConstructor(MethodAttributes.Public, CallingConventions.Standard, Type.EmptyTypes).GetILGenerator();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldnull);
        il.Emit(OpCodes.Ldnull);
        il.Emit(OpCodes.Call, screen.GetConstructors().Single());
        il.Emit(OpCodes.Ret);
        il = type.DefineMethod("OnBackPressed", MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig, typeof(bool), Type.EmptyTypes)
            .GetILGenerator();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldfld, closed);
        il.Emit(OpCodes.Ldc_I4_1);
        il.Emit(OpCodes.Add);
        il.Emit(OpCodes.Stfld, closed);
        il.Emit(OpCodes.Ldc_I4_1);
        il.Emit(OpCodes.Ret);
        return type.CreateType();
    });

    /// <summary>A screen that counts in <c>Closed</c> how often its close action was called.</summary>
    private static object Screen() => Activator.CreateInstance(CountingScreen.Value)!;

    /// <summary>
    /// The close X in a real composer behind an element that takes presses, as the scrollbar is: only a left click on the X itself closes,
    /// and a press whose release got lost ends when the mouse leaves.
    /// </summary>
    [GameInstalledFact]
    public void CloseX_OnlyALeftClickOnItCloses()
    {
        float scale = RuntimeEnv.GUIScale;
        try
        {
            RuntimeEnv.GUIScale = 1f;
            (int X, int Y) mouse = (0, 0);
            IInputAPI input = Fake.Create<IInputAPI>((name, _) => name switch { "get_MouseX" => mouse.X, "get_MouseY" => mouse.Y, _ => (object?)null });
            ICoreClientAPI capi = Fake.Create<ICoreClientAPI>((name, _) => name == "get_Input" ? input : null);
            object screen = Screen();
            FieldInfo closed = screen.GetType().GetField("Closed")!;
            int Closed() => (int)closed.GetValue(screen)!;
            var close = (GuiElement)Activator.CreateInstance(Mod(ModsScreen + "BetterModsCloseButton"), capi, ElementBounds.Fixed(200, 10, 24, 24), screen)!;
            GuiComposer composer = Composer(capi);
            composer.AddInteractiveElement(new PressTaker(capi, ElementBounds.Fixed(10, 10, 20, 80)), "scrollbar").AddInteractiveElement(close, "x");
            composer.Bounds.CalcWorldBounds();
            (int X, int Y) onX = (212, 22), beside = (20, 50);
            Assert.True(close.IsPositionInside(onX.X, onX.Y) && !close.IsPositionInside(beside.X, beside.Y));
            void Frame((int X, int Y) at)
            {
                mouse = at;
                close.RenderInteractiveElements(0.016f);
            }
            void Press((int X, int Y) at, EnumMouseButton button = EnumMouseButton.Left)
            {
                Frame(at);
                composer.OnMouseDown(new MouseEvent(at.X, at.Y, button, 0));
                Frame(at);
            }
            bool Release((int X, int Y) at, EnumMouseButton button = EnumMouseButton.Left)
            {
                Frame(at);
                var release = new MouseEvent(at.X, at.Y, button, 0);
                composer.OnMouseUp(release);
                return release.Handled;
            }

            Press(beside);
            Assert.False(Release(onX));
            Press(onX, EnumMouseButton.Right);
            Assert.False(Release(onX, EnumMouseButton.Right));
            Press(onX);
            Assert.False(Release(beside));
            Press(onX); // its release never comes
            Press(beside);
            Assert.False(Release(onX));
            Assert.Equal(0, Closed());

            Press(onX);
            Assert.Equal(0, Closed());
            Assert.True(Release(onX));
            Assert.Equal(1, Closed());
            Assert.False(Release(onX));
            Assert.Equal(1, Closed());
        }
        finally
        {
            RuntimeEnv.GUIScale = scale;
        }
    }

    // ---------- queue cards ----------

    /// <summary>The fields of BetterMods' queue card that BetterUIX reads.</summary>
    private sealed class Card : GuiElement
    {
        public string title = "Stone Quarry", subline = "stonequarry 3.0.1", status = "waiting";
        public bool statusIsError = false, hasCheckbox = true, isChecked = true, dimmed = false;
        public LoadedTexture cardTexture = new(null) { IgnoreUndisposed = true };

        public Card(ICoreClientAPI capi) : base(capi, ElementBounds.Fixed(0, 0, 400, 70)) => Bounds.ParentBounds = ElementBounds.Empty;
    }

    /// <summary>The record of field accessors for <see cref="Card"/>, as <c>Apply</c> makes it for BetterMods' type.</summary>
    private static object CardFields(Type windows)
    {
        MethodInfo access = Loaded.Value.Harmony.GetType("HarmonyLib.AccessTools", throwOnError: true)!.GetMethods(Static)
            .Single(m => m.Name == "FieldRefAccess" && m.GetGenericArguments().Length == 1
                && m.GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { typeof(Type), typeof(string) }));
        ConstructorInfo create = windows.GetNestedType("CardFields", BindingFlags.NonPublic)!.GetConstructors().Single();
        return create.Invoke(create.GetParameters().Select(p =>
        {
            string field = p.Name == "Texture" ? "cardTexture" : char.ToLowerInvariant(p.Name![0]) + p.Name[1..];
            return access.MakeGenericMethod(typeof(Card).GetField(field)!.FieldType).Invoke(null, new object[] { typeof(Card), field });
        }).ToArray());
    }

    /// <summary>
    /// One picture per card, a new one only for another size, scale or theme; BetterMods draws its own (true) when the part is off or
    /// BetterUIX's drawing fails.
    /// </summary>
    [GameInstalledFact]
    public void QueueCard_IsBakedOnce_AndLeftToBetterModsWhenOff()
    {
        CrashReproHost.EnsureNativeCairo();
        Type windows = Mod(ModsScreen + "BetterModsWindows"), state = Mod(ModsScreen + "ModsScreenState");
        Type runtime = Mod("BetterUIX.Vanilla.MainMenu.MainMenuUixRuntime"), host = Mod("BetterUIX.Vanilla.MainMenu.MainMenuHost");
        PropertyInfo bridge = state.GetProperty("Bridge", Static)!;
        FieldInfo theme = host.GetField("theme", Static)!, fontsTried = runtime.GetField("fontsTried", Static)!, hostLogger = host.GetField("logger", Static)!;
        (object? Theme, object? Tried, object? Logger) saved = (theme.GetValue(null), fontsTried.GetValue(null), hostLogger.GetValue(null));
        float scale = RuntimeEnv.GUIScale;
        int bakes = 0;
        bool broken = false;
        IGuiAPI gui = Fake.Create<IGuiAPI>((name, args) =>
        {
            if (name == "LoadOrUpdateCairoTexture")
            {
                if (broken)
                {
                    throw new InvalidOperationException("no texture");
                }
                bakes++;
                ((LoadedTexture)args[2]!).TextureId = 1;
            }
            return null;
        });
        ICoreClientAPI capi = Fake.Create<ICoreClientAPI>((name, _) => name == "get_Gui" ? gui : null);
        var logger = new RecordingLogger();
        bool Skips(Card card) => !(bool)Call(windows, "CardPrefix", card, capi)!;
        try
        {
            RuntimeEnv.GUIScale = 1f;
            fontsTried.SetValue(null, true); // the bundled fonts are not next to this copy of the mod
            hostLogger.SetValue(null, logger);
            theme.SetValue(null, ThemeOf(UixThemePresets.Ids.First()));
            Call(state, "Reset");
            Call(windows, "Reset");
            var card = new Card(capi);
            Assert.False(Skips(card)); // not patched
            windows.GetField("card", Static)!.SetValue(null, CardFields(windows));
            Assert.False(Skips(card)); // the Mods screen restyle is not applied
            Assert.Equal(0, bakes);
            bridge.SetValue(null, RuntimeHelpers.GetUninitializedObject(bridge.PropertyType));

            void Bakes(int expected, string why)
            {
                Assert.True(Skips(card) && Skips(card), $"{why}: BetterMods bakes it ({string.Join(" | ", logger.Warnings)})");
                Assert.True(bakes == expected, $"{why}: {bakes} bakes instead of {expected}");
            }
            Bakes(1, "first");
            card.Bounds.fixedWidth = 420;
            Bakes(2, "another size");
            RuntimeEnv.GUIScale = 1.25f;
            Bakes(3, "another scale");
            theme.SetValue(null, ThemeOf(UixThemePresets.Ids.Last()));
            Bakes(4, "another theme");
            Assert.True(Skips(new Card(capi)));
            Assert.Equal(5, bakes); // BetterMods makes new cards on a refresh
            Assert.Empty(logger.Warnings);

            broken = true;
            Assert.False(Skips(new Card(capi)));
            Assert.Single(logger.Warnings);
            broken = false;
            Assert.False(Skips(card)); // the part is off from now on
            Assert.Equal(5, bakes);
        }
        finally
        {
            Call(windows, "Reset");
            Call(state, "Reset");
            theme.SetValue(null, saved.Theme);
            fontsTried.SetValue(null, saved.Tried);
            hostLogger.SetValue(null, saved.Logger);
            RuntimeEnv.GUIScale = scale;
        }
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
