using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Tests.Theme;
using Vintagestory.API.Common;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// <c>MainMenuGcCatchUpFeature</c> (mod source; the test project does not load the mod): the transpiler counts the
/// <c>ensureLOHCompacted</c> call sites first and bails (Warning, vanilla kept) unless there is exactly one, takes its patch off again
/// when the IL Harmony hands over no longer has the call, and the feature is registered in <c>MainMenuHost</c> under its key.
/// </summary>
public class MainMenuGcCatchUpFeatureSourceTests
{
    private static string Code(params string[] parts)
    {
        string path = Path.Combine(new[] { MainMenuPlaygroundJsSyncTests.FindRepoRoot() }.Concat(parts).ToArray());
        Assert.True(File.Exists(path), path);
        return Regex.Replace(File.ReadAllText(path).Replace("\r\n", "\n"), @"//[^\n]*", "");
    }

    private static string Feature => Code("BetterUIX", "Vanilla", "MainMenu", "MainMenuGcCatchUpFeature.cs");

    /// <summary>The body of method <paramref name="name"/> (from its signature to the closing brace at the method's indent).</summary>
    private static string MethodBody(string source, string name)
    {
        Match m = Regex.Match(source,
            @"(?ms)^(?<indent>[ ]+)(public|private|internal)\s+static\s+[^\n(=]*?\b" + name + @"\([^)]*\)\s*\n\k<indent>\{(?<body>.*?)^\k<indent>\}");
        Assert.True(m.Success, $"method {name} not found.");
        return m.Groups["body"].Value;
    }

    [Fact]
    public void Apply_CountsSitesInTheOriginal_BailsUnlessExactlyOne_BeforePatching()
    {
        string body = MethodBody(Feature, "Apply");

        Match count = Regex.Match(body, @"int\s+(?<v>\w+)\s*=\s*CountSites\([^;]*PatchProcessor\.GetOriginalInstructions\(\s*render\s*\)");
        Assert.True(count.Success, "Apply does not count the call sites in PatchProcessor.GetOriginalInstructions(render).");
        string v = count.Groups["v"].Value;
        Match bail = Regex.Match(body, @"if\s*\(\s*" + v + @"\s*!=\s*1\s*\)\s*\{(?s:.*?)logger\.Warning\((?s:.*?)return\s+null\s*;\s*\}");
        Assert.True(bail.Success, $"Apply does not warn and return null when {v} != 1.");
        int patch = body.IndexOf("harmony.Patch(", StringComparison.Ordinal);
        Assert.True(count.Index < bail.Index && bail.Index < patch, "count, bail, then patch.");
        Assert.Matches(@"harmony\.Patch\(\s*render\s*,\s*transpiler\s*:", body);
    }

    [Fact]
    public void Apply_NotTranspiled_UnpatchesItsOwnTranspiler_AndReturnsNull()
    {
        string body = MethodBody(Feature, "Apply");
        Match check = Regex.Match(body,
            @"if\s*\(\s*!\s*transpiled\s*\)\s*\{\s*harmony\.Unpatch\(\s*render\s*,\s*transpiler\.method\s*\)\s*;(?s:.*?)logger\.Warning\((?s:.*?)return\s+null\s*;\s*\}");
        Assert.True(check.Success, "Apply does not take its transpiler off and return null when nothing was transpiled.");
        Assert.True(body.IndexOf("harmony.Patch(", StringComparison.Ordinal) < check.Index);
        Assert.Matches(@"transpiled\s*=\s*false\s*;\s*HarmonyMethod\s+transpiler", body); // cleared right before patching
        Assert.DoesNotContain("UnpatchAll", Feature);
    }

    [Fact]
    public void Apply_MissingMembers_WarnsAndReturnsNull()
    {
        string body = MethodBody(Feature, "Apply");
        Assert.Matches(@"if\s*\(\s*render\s+is\s+null\s*\|\|\s*compactMethod\s+is\s+null\s*\|\|\s*ClampMethod\s+is\s+null\s*\)\s*\{(?s:.*?)logger\.Warning\((?s:.*?)return\s+null\s*;", body);
        Assert.Matches(@"DeclaredMethod\(\s*home\s*,\s*""Render""\s*,\s*new\[\]\s*\{\s*typeof\(float\)\s*,\s*typeof\(long\)\s*,\s*typeof\(bool\)\s*\}\s*\)", body);
        Assert.Matches(@"DeclaredMethod\(\s*home\s*,\s*""ensureLOHCompacted""\s*,\s*new\[\]\s*\{\s*typeof\(float\)\s*\}\s*\)", body);
    }

    [Fact]
    public void Transpiler_SecondSiteReturnsUnchanged_InsertsClampBeforeTheOnlyCall()
    {
        string body = MethodBody(Feature, "Transpiler");
        Assert.Matches(@"if\s*\(\s*IsSite\(\s*code\[i\]\s*\)\s*\)\s*\{\s*if\s*\(\s*at\s*>=\s*0\s*\)\s*\{\s*return\s+code\s*;\s*\}\s*at\s*=\s*i\s*;", body);
        Assert.Matches(@"if\s*\(\s*at\s*<\s*0\s*\)\s*\{\s*return\s+code\s*;\s*\}", body);
        Assert.Single(Regex.Matches(body, @"code\.Insert\(\s*at\s*,\s*new\s+CodeInstruction\(\s*OpCodes\.Call\s*,\s*ClampMethod\s*\)\s*\)\s*;"));
        Assert.Single(Regex.Matches(body, @"transpiled\s*=\s*true\s*;"));
    }

    [Fact]
    public void ClampFrame_ReturnsUixClamp_LogsOnlyOncePerActivation()
    {
        string body = MethodBody(Feature, "ClampFrame");
        Assert.Matches(@"return\s+UixMainMenuGcCatchUp\.Clamp\(\s*dt\s*\)\s*;\s*$", body.TrimEnd());
        Assert.Matches(@"if\s*\(\s*UixMainMenuGcCatchUp\.IsCapped\(\s*dt\s*\)\s*&&\s*!\s*loggedCap\s*\)", body);
        Assert.Contains("catch (Exception)", body);
        Assert.Matches(@"loggedCap\s*=\s*false\s*;", MethodBody(Feature, "Reset"));
    }

    [Fact]
    public void Host_RegistersTheFeature_UnderItsKey()
    {
        string host = Code("BetterUIX", "Vanilla", "MainMenu", "MainMenuHost.cs");
        Assert.Single(Regex.Matches(host,
            @"new\(\s*MainMenuGcCatchUpFeature\.Name\s*,\s*UixVanillaUiConfigJson\.CapMainMenuGcCatchUpKey\s*,\s*c\s*=>\s*c\.CapMainMenuGcCatchUp\s*,\s*"
            + @"MainMenuGcCatchUpFeature\.Apply\s*,\s*MainMenuGcCatchUpFeature\.Reset\s*\)"));
    }
}

/// <summary>
/// The feature against the installed game (VS 1.22.7 <c>VintagestoryLib</c>) and the BUILT mod (<c>BetterUIX.dll</c>, the game's own
/// <c>0Harmony</c>) in a private <see cref="MainMenuApiGuardTests.GameLoadContext"/>: vanilla's <c>GuiScreenMainRight.Render</c> holds
/// exactly one <c>ensureLOHCompacted(dt)</c> call (loaded as <c>this, dt</c>), the constants of
/// <see cref="UixMainMenuGcCatchUpTests"/>' model are vanilla's, the mod's transpiler inserts exactly one <c>ClampFrame</c> call before
/// it on the real IL (and leaves IL with zero or two sites unchanged), <c>ClampFrame</c> clamps, and <c>Apply</c> really patches
/// <c>Render</c> with a real Harmony. Each test resets the feature's statics. Runs in the non-parallel global-state collection
/// (process-wide Harmony state). Skipped when the game is not installed.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class MainMenuGcCatchUpFeatureGameTests : IDisposable
{
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static
        | BindingFlags.DeclaredOnly;
    private const string HarmonyId = "betteruix.tests.gc-catch-up";

    private static readonly Lazy<ModUnderTest> Mod = new(() => new ModUnderTest());

    private readonly ModUnderTest mod;

    public MainMenuGcCatchUpFeatureGameTests()
    {
        mod = Mod.Value;
        mod.ResetStatics();
    }

    public void Dispose()
    {
        mod.UnpatchAll();
        mod.ResetStatics();
    }

    // ---------- vanilla IL ----------

    [GameInstalledFact]
    public void VanillaRender_HasExactlyOneEnsureLOHCompactedCall_WithThisAndDt()
    {
        List<(OpCode Op, long Operand)> il = Decode(mod.Render);
        int token = mod.Compact.MetadataToken;
        int[] sites = il.Select((ins, i) => (ins, i))
            .Where(x => (x.ins.Op == OpCodes.Call || x.ins.Op == OpCodes.Callvirt) && x.ins.Operand == token)
            .Select(x => x.i).ToArray();

        int site = Assert.Single(sites);
        Assert.True(site >= 2);
        Assert.Equal(OpCodes.Ldarg_0, il[site - 2].Op);
        Assert.Equal(OpCodes.Ldarg_1, il[site - 1].Op); // dt
    }

    [GameInstalledFact]
    public void VanillaMembers_Shape()
    {
        Assert.False(mod.Render.IsStatic);
        Assert.True(mod.Render.IsPublic);
        Assert.Equal(typeof(void), mod.Render.ReturnType);
        Assert.False(mod.Compact.IsStatic);
        Assert.True(mod.Compact.IsPrivate);
        Assert.Equal(typeof(void), mod.Compact.ReturnType);
        Assert.Equal(typeof(float), mod.Home.GetField("gcCollectAccum", Declared)?.FieldType);
        Assert.Equal(typeof(int), mod.Home.GetField("gcCollectAttempts", Declared)?.FieldType);
    }

    [GameInstalledFact]
    public void VanillaTimerConstants_MatchTheModel()
    {
        // OnScreenLoaded: accum = -5.
        List<(OpCode Op, long Operand)> loaded = Decode(mod.Home.GetMethod("OnScreenLoaded", Declared, null, Type.EmptyTypes, null)!);
        Assert.Contains(loaded, i => i.Op == OpCodes.Ldc_R4 && BitConverter.Int32BitsToSingle((int)i.Operand) == -5f);

        // ensureLOHCompacted: attempts > 6, 300 MB, accum > 1, reset to 0.
        List<(OpCode Op, long Operand)> ensure = Decode(mod.Compact);
        float[] floats = ensure.Where(i => i.Op == OpCodes.Ldc_R4).Select(i => BitConverter.Int32BitsToSingle((int)i.Operand)).ToArray();
        Assert.Contains(1f, floats);
        Assert.Contains(0f, floats);
        Assert.Contains(ensure, i => i.Op == OpCodes.Ldc_I4_6);
        Assert.Contains(ensure, i => i.Op == OpCodes.Ldc_I4 && i.Operand == 300);

        // The field initialiser: accum starts at -2 before the first OnScreenLoaded.
        ConstructorInfo ctor = Assert.Single(mod.Home.GetConstructors(Declared & ~BindingFlags.Static));
        Assert.Contains(Decode(ctor), i => i.Op == OpCodes.Ldc_R4 && BitConverter.Int32BitsToSingle((int)i.Operand) == -2f);
    }

    // ---------- the built transpiler on the real IL ----------

    [GameInstalledFact]
    public void CountSites_OnTheOriginal_IsOne()
    {
        mod.CompactMethod = mod.Compact;
        Assert.Equal(1, mod.CountSites(mod.Original()));
    }

    [GameInstalledFact]
    public void Transpiler_RealIl_InsertsOneClampFrameCall_RightBeforeTheCall_RestUnchanged()
    {
        mod.CompactMethod = mod.Compact;
        IList original = mod.Original();

        IList result = mod.Transpile(original); // the transpiler copies its input: the original list is not changed

        Assert.True(mod.Transpiled);
        Assert.Equal(original.Count + 1, result.Count);
        int[] sites = Enumerable.Range(0, result.Count).Where(i => Equals(mod.OperandOf(result[i]), mod.Compact)).ToArray();
        int site = Assert.Single(sites);
        object inserted = result[site - 1]!;
        Assert.Equal(OpCodes.Call, mod.OpCodeOf(inserted));
        MethodInfo clamp = Assert.IsAssignableFrom<MethodInfo>(mod.OperandOf(inserted));
        Assert.Equal("ClampFrame", clamp.Name);
        Assert.Same(mod.Feature, clamp.DeclaringType);
        Assert.Equal(typeof(float), clamp.ReturnType);
        Assert.Equal(new[] { typeof(float) }, clamp.GetParameters().Select(p => p.ParameterType));
        Assert.Equal(1, Enumerable.Range(0, result.Count).Count(i => Equals(mod.OperandOf(result[i]), clamp)));

        // Every other instruction is the original one (same object, labels and blocks kept), in order.
        var rest = result.Cast<object>().Where((_, i) => i != site - 1).ToList();
        Assert.Equal(original.Count, rest.Count);
        for (int i = 0; i < rest.Count; i++)
        {
            Assert.Same(original[i], rest[i]);
        }
        Assert.Equal(1, mod.CountSites(original));

        mod.Reset();
        Assert.False(mod.Transpiled);
    }

    [GameInstalledFact]
    public void Transpiler_TwoSites_ReturnsUnchanged()
    {
        mod.CompactMethod = mod.Compact;
        IList code = mod.Original();
        int site = Enumerable.Range(0, code.Count).Single(i => Equals(mod.OperandOf(code[i]), mod.Compact));
        code.Insert(site + 1, mod.NewInstruction(OpCodes.Call, mod.Compact));
        int before = code.Count;

        IList result = mod.Transpile(code);

        Assert.False(mod.Transpiled);
        Assert.Equal(before, result.Count);
        Assert.DoesNotContain(result.Cast<object>(), i => mod.OperandOf(i) is MethodInfo { Name: "ClampFrame" });
    }

    [GameInstalledFact]
    public void Transpiler_NoSite_ReturnsUnchanged()
    {
        mod.CompactMethod = mod.Compact;
        IList code = mod.Original();
        code.RemoveAt(Enumerable.Range(0, code.Count).Single(i => Equals(mod.OperandOf(code[i]), mod.Compact)));
        int before = code.Count;

        IList result = mod.Transpile(code);

        Assert.False(mod.Transpiled);
        Assert.Equal(before, result.Count);
    }

    [GameInstalledFact]
    public void Transpiler_BeforeApply_NoCompactMethod_ReturnsUnchanged()
    {
        mod.CompactMethod = null;
        IList original = mod.Original();

        IList result = mod.Transpile(mod.Original());

        Assert.False(mod.Transpiled);
        Assert.Equal(original.Count, result.Count);
    }

    // ---------- ClampFrame ----------

    [GameInstalledFact]
    public void ClampFrame_Clamps_LogFlagSetOnlyByACappedFrame_ClearedByReset()
    {
        Assert.Equal(0.016f, mod.ClampFrame(0.016f));
        Assert.Equal(0.25f, mod.ClampFrame(0.25f));
        Assert.Equal(-1f, mod.ClampFrame(-1f));
        Assert.True(float.IsNaN(mod.ClampFrame(float.NaN)));
        Assert.False(mod.LoggedCap);

        Assert.Equal(UixMainMenuGcCatchUp.MaxFrameSeconds, mod.ClampFrame(14f));
        Assert.True(mod.LoggedCap);
        Assert.Equal(UixMainMenuGcCatchUp.MaxFrameSeconds, mod.ClampFrame(float.PositiveInfinity));
        Assert.True(mod.LoggedCap);

        mod.Reset();
        Assert.False(mod.LoggedCap);
    }

    // ---------- Apply with a real Harmony ----------

    [GameInstalledFact]
    public void Apply_PatchesRenderWithTheTranspiler_NoWarning()
    {
        var logger = new RecordingLogger();

        IReadOnlyList<MethodBase>? patched = mod.Apply(logger);

        Assert.True(patched is not null, "Apply returned null: " + string.Join(" | ", logger.Warnings));
        Assert.Same(mod.Render, Assert.Single(patched!));
        Assert.Empty(logger.Warnings);
        Assert.True(mod.Transpiled);
        Assert.Equal(new[] { HarmonyId }, mod.TranspilerOwners(mod.Render));
    }

    /// <summary>
    /// Harmony finds the patch methods again by module version id: the copy under test must be the only one with its id, whatever other copies
    /// of the mod other tests have loaded (<see cref="MainMenuApiGuardTests.GameLoadContext.LoadModForPatching"/>).
    /// </summary>
    [GameInstalledFact]
    public void PatchedModCopy_HasItsOwnModuleVersionId()
    {
        Assembly other = new MainMenuApiGuardTests.GameLoadContext(MainMenuApiGuardTests.GameDir).LoadFromAssemblyPath(MainMenuApiGuardTests.FindModAssembly());
        Assert.Equal(other.FullName, mod.Feature.Assembly.FullName);
        Assembly only = Assert.Single(AppDomain.CurrentDomain.GetAssemblies(),
            a => a.ManifestModule.ModuleVersionId == mod.Feature.Module.ModuleVersionId);
        Assert.Same(mod.Feature.Assembly, only);
    }

    // ---------- helpers ----------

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

    private static readonly Dictionary<short, OpCode> OneByte = new();
    private static readonly Dictionary<short, OpCode> TwoByte = new();

    static MainMenuGcCatchUpFeatureGameTests()
    {
        foreach (FieldInfo field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (field.GetValue(null) is OpCode op)
            {
                (op.Size == 1 ? OneByte : TwoByte)[(short)(op.Value & 0xFF)] = op;
            }
        }
    }

    /// <summary>The method's IL as (opcode, raw operand) pairs; tokens and numbers as read, branch / switch operands not needed here.</summary>
    private static List<(OpCode Op, long Operand)> Decode(MethodBase method)
    {
        byte[] il = method.GetMethodBody()?.GetILAsByteArray() ?? throw new InvalidOperationException($"{method.Name} has no body");
        var result = new List<(OpCode, long)>();
        int pos = 0;
        while (pos < il.Length)
        {
            OpCode op = il[pos] == 0xFE ? TwoByte[il[++pos]] : OneByte[il[pos]];
            pos++;
            long operand = 0;
            switch (op.OperandType)
            {
                case OperandType.InlineNone:
                    break;
                case OperandType.ShortInlineBrTarget:
                case OperandType.ShortInlineI:
                case OperandType.ShortInlineVar:
                    operand = (sbyte)il[pos];
                    pos += 1;
                    break;
                case OperandType.InlineVar:
                    operand = BitConverter.ToInt16(il, pos);
                    pos += 2;
                    break;
                case OperandType.InlineI8:
                case OperandType.InlineR:
                    operand = BitConverter.ToInt64(il, pos);
                    pos += 8;
                    break;
                case OperandType.InlineSwitch:
                    int count = BitConverter.ToInt32(il, pos);
                    pos += 4 + 4 * count;
                    break;
                default:
                    operand = BitConverter.ToInt32(il, pos);
                    pos += 4;
                    break;
            }
            result.Add((op, operand));
        }
        return result;
    }

    private sealed class ModUnderTest
    {
        private readonly Type harmonyType;
        private readonly Type codeInstruction;
        private readonly MethodInfo getOriginal;
        private object? harmony;

        public Type Home { get; }
        public MethodInfo Render { get; }
        public MethodInfo Compact { get; }
        public Type Feature { get; }

        public ModUnderTest()
        {
            var context = new MainMenuApiGuardTests.GameLoadContext(MainMenuApiGuardTests.GameDir);
            Assembly game = context.LoadFromAssemblyPath(MainMenuApiGuardTests.GameLibPath);
            Assembly assembly = context.LoadModForPatching();
            Assembly harmonyAssembly = context.LoadFromAssemblyName(new AssemblyName("0Harmony"));
            harmonyType = harmonyAssembly.GetType("HarmonyLib.Harmony", throwOnError: true)!;
            codeInstruction = harmonyAssembly.GetType("HarmonyLib.CodeInstruction", throwOnError: true)!;
            Type processor = harmonyAssembly.GetType("HarmonyLib.PatchProcessor", throwOnError: true)!;
            getOriginal = processor.GetMethods(BindingFlags.Public | BindingFlags.Static).Single(m => m.Name == "GetOriginalInstructions"
                && m.GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { typeof(MethodBase), typeof(ILGenerator) }));

            Home = game.GetType("GuiScreenMainRight", throwOnError: true)!; // global namespace in VintagestoryLib
            Render = Home.GetMethod("Render", Declared, null, new[] { typeof(float), typeof(long), typeof(bool) }, null)
                ?? throw new InvalidOperationException("GuiScreenMainRight.Render(float, long, bool) not found");
            Compact = Home.GetMethod("ensureLOHCompacted", Declared, null, new[] { typeof(float) }, null)
                ?? throw new InvalidOperationException("GuiScreenMainRight.ensureLOHCompacted(float) not found");
            Feature = assembly.GetType("BetterUIX.Vanilla.MainMenu.MainMenuGcCatchUpFeature", throwOnError: true)!;
            Assert.NotNull(Feature.GetField("ClampMethod", Static)!.GetValue(null));
        }

        public MethodInfo? CompactMethod
        {
            get => (MethodInfo?)Feature.GetField("compactMethod", Static)!.GetValue(null);
            set => Feature.GetField("compactMethod", Static)!.SetValue(null, value);
        }

        public bool Transpiled => (bool)Feature.GetField("transpiled", Static)!.GetValue(null)!;

        public bool LoggedCap => (bool)Feature.GetField("loggedCap", Static)!.GetValue(null)!;

        public void Reset() => Feature.GetMethod("Reset", Static)!.Invoke(null, null);

        public void ResetStatics()
        {
            Reset();
            CompactMethod = null;
        }

        /// <summary>A fresh <c>List&lt;CodeInstruction&gt;</c> of vanilla's <c>Render</c> (Harmony's view of the original IL).</summary>
        public IList Original() => (IList)getOriginal.Invoke(null, new object?[] { Render, null })!;

        public int CountSites(IList code) => (int)Feature.GetMethod("CountSites", Static)!.Invoke(null, new object[] { code })!;

        public IList Transpile(IList code)
        {
            var result = (IEnumerable)Feature.GetMethod("Transpiler", Static)!.Invoke(null, new object[] { code })!;
            var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(codeInstruction))!;
            foreach (object item in result)
            {
                list.Add(item);
            }
            return list;
        }

        public object NewInstruction(OpCode op, object? operand) => Activator.CreateInstance(codeInstruction, op, operand)!;

        public OpCode OpCodeOf(object instruction) => (OpCode)codeInstruction.GetField("opcode")!.GetValue(instruction)!;

        public object? OperandOf(object? instruction) => instruction is null ? null : codeInstruction.GetField("operand")!.GetValue(instruction);

        public float ClampFrame(float dt) => (float)Feature.GetMethod("ClampFrame", Static)!.Invoke(null, new object[] { dt })!;

        public IReadOnlyList<MethodBase>? Apply(ILogger logger)
        {
            harmony ??= Activator.CreateInstance(harmonyType, HarmonyId)!;
            return (IReadOnlyList<MethodBase>?)Feature.GetMethod("Apply", Static)!.Invoke(null, new object[] { harmony, logger });
        }

        /// <summary>Owners of the transpilers on <paramref name="method"/> (<c>Harmony.GetPatchInfo</c>).</summary>
        public string[] TranspilerOwners(MethodBase method)
        {
            object? info = harmonyType.GetMethod("GetPatchInfo", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, new object[] { method });
            if (info is null)
            {
                return Array.Empty<string>();
            }
            var transpilers = (IEnumerable)info.GetType().GetField("Transpilers")!.GetValue(info)!;
            return transpilers.Cast<object>().Select(p => (string)p.GetType().GetField("owner")!.GetValue(p)!).ToArray();
        }

        public void UnpatchAll()
        {
            if (harmony is not null)
            {
                harmonyType.GetMethod("UnpatchAll", new[] { typeof(string) })!.Invoke(harmony, new object[] { HarmonyId });
            }
        }
    }
}
