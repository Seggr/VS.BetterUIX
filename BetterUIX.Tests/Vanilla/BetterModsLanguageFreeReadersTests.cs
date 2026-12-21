using System;
using System.Reflection;
using System.Reflection.Emit;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The mod's own readers of BetterMods' language-free data that need no BetterMods screen: <c>BetterModsPlaystyles.Usable</c> and the colour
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
