using System;
using System.Reflection;
using System.Reflection.Emit;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The mod's own readers of BetterMods' language-free data that need no BetterMods screen: <c>BetterModsPlaystyles.Usable</c>, the titles of
/// the questions without a popup id (<c>BetterModsQuestionTitles.Resolve</c>) and the colour
/// comparison behind the notice tone (<c>BetterModsPopups.Same</c>). Loads the built mod dll (game install required).
/// </summary>
public sealed class BetterModsLanguageFreeReadersTests
{
    private const BindingFlags Static = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

    /// <summary>A method of a freshly loaded mod assembly, so with its own static state.</summary>
    private static MethodInfo ModMethod(string type, string method)
    {
        var context = new MainMenuApiGuardTests.GameLoadContext(MainMenuApiGuardTests.GameDir);
        Assembly mod = context.LoadFromAssemblyPath(MainMenuApiGuardTests.FindModAssembly());
        return mod.GetType("BetterUIX.Vanilla.MainMenu." + type, throwOnError: true)!.GetMethod(method, Static)
            ?? throw new MissingMethodException(type, method);
    }

    /// <summary>
    /// Unknown without BetterMods, and asked again once its assembly is there (one test: the stand-in stays loaded for the process).
    /// </summary>
    [GameInstalledFact]
    public void Usable_UnknownWithoutBetterMods_ThenWhatItsPresetSays()
    {
        MethodInfo method = ModMethod("WorldsWindow.BetterModsPlaystyles", "Usable");
        bool? Usable(string? code) => (bool?)method.Invoke(null, new object?[] { code });

        Assert.Null(Usable(null));
        Assert.Null(Usable("good"));

        DefineBetterMods();
        Assert.True(Usable("good"));
        Assert.False(Usable("bad"));
        Assert.Null(Usable("not-a-preset"));
        Assert.Null(Usable(null));
    }

    /// <summary>
    /// The question titles come from BetterMods' own rules: nothing without them, then the methods, a property and a constant (one test:
    /// the stand-in stays loaded for the process).
    /// </summary>
    [GameInstalledFact]
    public void QuestionTitles_NoneWithoutTheRules_ThenWhatTheySay()
    {
        MethodInfo resolve = ModMethod("ModsScreen.BetterModsQuestionTitles", "Resolve");
        string?[] Read()
        {
            object titles = resolve.Invoke(null, null)!;
            string? Call(string property, params object[] args)
                => (string?)((Delegate?)titles.GetType().GetProperty(property)!.GetValue(titles))?.DynamicInvoke(args);
            return new[] { Call("Purge", "Kiln"), Call("Restore", 3), Call("RestoreFailed"), Call("Restart"), Call("Uninstall", "Kiln") };
        }

        Assert.Equal(new string?[5], Read());
        DefineQuestionRules();
        Assert.Equal(new[] { "purge Kiln", "some mods", "failed", "restart", "uninstall Kiln" }, Read());
    }

    /// <summary>BetterMods' purge and restore rules with their titles as a method, a property and a constant.</summary>
    private static void DefineQuestionRules()
    {
        const TypeAttributes staticClass = TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.Sealed;
        const MethodAttributes staticMethod = MethodAttributes.Public | MethodAttributes.Static;
        ModuleBuilder module = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("BetterModsQuestions"), AssemblyBuilderAccess.Run)
            .DefineDynamicModule("BetterModsQuestions");
        TypeBuilder purge = module.DefineType("BetterMods.Profiles.VersionPurgeRules", staticClass);
        ILGenerator il;
        foreach ((string method, string text) in new[] { ("ConfirmTitle", "purge "), ("UninstallTitle", "uninstall ") })
        {
            il = purge.DefineMethod(method, staticMethod, typeof(string), new[] { typeof(string) }).GetILGenerator();
            il.Emit(OpCodes.Ldstr, text);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Call, typeof(string).GetMethod(nameof(string.Concat), new[] { typeof(string), typeof(string) })!);
            il.Emit(OpCodes.Ret);
        }
        purge.CreateType();

        TypeBuilder restore = module.DefineType("BetterMods.Profiles.WorldRestoreRules", staticClass);
        il = restore.DefineMethod("PromptTitle", staticMethod, typeof(string), new[] { typeof(int) }).GetILGenerator();
        il.Emit(OpCodes.Ldstr, "some mods");
        il.Emit(OpCodes.Ret);
        MethodBuilder get = restore.DefineMethod("get_FailureTitle", staticMethod | MethodAttributes.SpecialName, typeof(string), Type.EmptyTypes);
        il = get.GetILGenerator();
        il.Emit(OpCodes.Ldstr, "failed");
        il.Emit(OpCodes.Ret);
        restore.DefineProperty("FailureTitle", PropertyAttributes.None, typeof(string), null).SetGetMethod(get);
        restore.DefineField("RestartTitle", typeof(string), FieldAttributes.Public | FieldAttributes.Static | FieldAttributes.Literal).SetConstant("restart");
        restore.CreateType();
    }

    /// <summary>A BetterMods assembly whose <c>CustomPlaystyles.Find</c> knows the presets "good" (usable) and "bad" (not).</summary>
    private static void DefineBetterMods()
    {
        ModuleBuilder module = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("BetterMods"), AssemblyBuilderAccess.Run).DefineDynamicModule("BetterMods");
        TypeBuilder preset = module.DefineType("BetterMods.Playstyles.BuiltPlaystyle", TypeAttributes.Public);
        ConstructorBuilder create = preset.DefineDefaultConstructor(MethodAttributes.Public);
        FieldBuilder usable = preset.DefineField("Usable", typeof(bool), FieldAttributes.Public);
        preset.CreateType();

        TypeBuilder playstyles = module.DefineType("BetterMods.Playstyles.CustomPlaystyles", TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.Sealed);
        ILGenerator il = playstyles.DefineMethod("Find", MethodAttributes.Public | MethodAttributes.Static, preset, new[] { typeof(string) }).GetILGenerator();
        MethodInfo equals = typeof(string).GetMethod(nameof(string.Equals), new[] { typeof(string), typeof(string) })!;
        foreach ((string code, bool value) in new[] { ("good", true), ("bad", false) })
        {
            Label next = il.DefineLabel();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldstr, code);
            il.Emit(OpCodes.Call, equals);
            il.Emit(OpCodes.Brfalse, next);
            il.Emit(OpCodes.Newobj, create);
            il.Emit(OpCodes.Dup);
            il.Emit(value ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Stfld, usable);
            il.Emit(OpCodes.Ret);
            il.MarkLabel(next);
        }
        il.Emit(OpCodes.Ldnull);
        il.Emit(OpCodes.Ret);
        playstyles.CreateType();
    }

    [GameInstalledFact]
    public void SameColour_AlphaAside_MissingOrShortIsNotTheSame()
    {
        MethodInfo method = ModMethod("ModsScreen.BetterModsPopups", "Same");
        bool Same(double[]? a, double[]? b) => (bool)method.Invoke(null, new object?[] { a, b })!;
        double[] red = { 1, 0.5, 0.5, 1 };

        Assert.True(Same(red, new[] { 1, 0.5, 0.5, 0.3 }));
        Assert.True(Same(red, new[] { 1, 0.505, 0.5 }));
        Assert.False(Same(red, new[] { 1, 0.5, 0.6, 1 }));
        Assert.False(Same(red, null));
        Assert.False(Same(null, red));
        Assert.False(Same(null, null));
        Assert.False(Same(red, new[] { 1, 0.5 }));
        Assert.False(Same(new[] { 1, 0.5 }, red));
    }
}
