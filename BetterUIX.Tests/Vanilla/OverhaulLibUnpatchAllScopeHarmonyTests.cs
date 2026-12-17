using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Runtime.CompilerServices;
using System.Threading;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The Harmony side of the Overhaul lib legacy compat 1.2.18 <c>UnpatchAll(null)</c> workaround (<c>BetterUIX.Vanilla.OverhaulLibUnpatchAllScope</c>),
/// run against the BUILT mod (<c>BetterUIX.dll</c>) and the game's own <c>0Harmony</c> (VS 1.22.7: 2.4.2) in a private
/// <see cref="MainMenuApiGuardTests.GameLoadContext"/>, with real patches:
/// <list type="bullet">
/// <item>the shape the prefix relies on: <c>Harmony.UnpatchAll(string harmonyID)</c> is an instance method with that parameter name;</item>
/// <item>the prefix itself (invoked directly): only a null id on an <c>OverhaulLib:Transpilers</c> instance with the gate on is rewritten;</item>
/// <item><c>Install</c>: gate decided from switch + <c>ModCompat.IsActive</c>, prefix applied once under <c>betteruix.vanilla</c>, idempotent;</item>
/// <item>end to end: a dummy method patched by two other owners and by <c>OverhaulLib:Transpilers</c>; their
/// <c>new Harmony("OverhaulLib:Transpilers").UnpatchAll(null)</c> removes only their own patch, the others (and the prefix) stay, and the
/// workaround logs its Notification and Error once.</item>
/// </list>
/// Every test resets the scope's statics (gate, harmony, fallback logger), rebinds <c>ModCompat</c> to a recording API and resets its rate
/// limiter. Clean-up is owner-scoped only (<c>Unpatch(original, All, owner)</c>); <c>UnpatchAll</c> without an id is never called with
/// the gate off. Runs in the non-parallel global-state collection (process-wide Harmony state). Skipped when the game is not installed.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class OverhaulLibUnpatchAllScopeHarmonyTests : IDisposable
{
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private const string OurHarmonyId = "betteruix.vanilla";
    private const string Theirs = "OverhaulLib:Transpilers";
    private const string OwnerA = "betteruix.tests.unpatchall-scope.owner-a";
    private const string OwnerB = "betteruix.tests.unpatchall-scope.owner-b";

    private static readonly Lazy<ModUnderTest> Mod = new(() => new ModUnderTest());

    private readonly ModUnderTest mod;
    private readonly Recorder recorder = new();
    private readonly ICoreClientAPI capi;

    public OverhaulLibUnpatchAllScopeHarmonyTests()
    {
        mod = Mod.Value;
        capi = RecordingApi.Create(recorder);
        mod.Reset(capi);
        Dummy.Reset();
    }

    public void Dispose()
    {
        // Owner-scoped clean-up: our test owners and theirs on the dummy, our prefix on UnpatchAll. Never UnpatchAll(null).
        mod.UnpatchOwner(Dummy.TargetMethod, OwnerA);
        mod.UnpatchOwner(Dummy.TargetMethod, OwnerB);
        mod.UnpatchOwner(Dummy.TargetMethod, Theirs);
        mod.UnpatchOwner(mod.UnpatchAllMethod, OurHarmonyId);
        mod.ResetStatics();
    }

    // ---------- Shape ----------

    [GameInstalledFact]
    public void UnpatchAll_String_IsAnInstanceMethod_WithParameterHarmonyID()
    {
        MethodInfo method = mod.UnpatchAllMethod;
        Assert.False(method.IsStatic);
        Assert.Equal(typeof(void), method.ReturnType);
        Assert.Equal("HarmonyLib.Harmony", method.DeclaringType!.FullName);
        ParameterInfo p = Assert.Single(method.GetParameters());
        Assert.Equal("harmonyID", p.Name);
        Assert.Equal(typeof(string), p.ParameterType);
    }

    [GameInstalledFact]
    public void GameHarmony_Is_2_4_2()
    {
        Assert.Equal(new Version(2, 4, 2, 0), mod.HarmonyAssembly.GetName().Version);
    }

    [GameInstalledFact]
    public void Original_FindsUnpatchAll()
    {
        Assert.Equal(mod.UnpatchAllMethod, mod.Original());
    }

    [GameInstalledFact]
    public void Prefix_Shape_InstanceAndByRefHarmonyId()
    {
        MethodInfo prefix = mod.PrefixMethod;
        Assert.True(prefix.IsStatic);
        ParameterInfo[] ps = prefix.GetParameters();
        Assert.Equal(2, ps.Length);
        Assert.Equal("__instance", ps[0].Name);
        Assert.Equal(mod.HarmonyType, ps[0].ParameterType);
        Assert.Equal("harmonyID", ps[1].Name);
        Assert.Equal(typeof(string).MakeByRefType(), ps[1].ParameterType);
    }

    [GameInstalledFact]
    public void Fixture_ModCopyHasAUniqueModuleVersionId()
    {
        Guid mvid = mod.ModAssembly.ManifestModule.ModuleVersionId;
        Assert.Single(AppDomain.CurrentDomain.GetAssemblies(), a => a.ManifestModule.ModuleVersionId == mvid);
        Assert.Equal(mod.ModAssembly, mod.PrefixMethod.Module.Assembly);
    }

    // ---------- Prefix, invoked directly ----------

    [GameInstalledFact]
    public void Prefix_GateOn_NullIdOnTheirInstance_BecomesTheirId_AndLogsOnce()
    {
        mod.GateOn = true;
        mod.FallbackLogger = capi.Logger;
        Assert.Equal(Theirs, mod.InvokePrefix(mod.NewHarmony(Theirs), null));
        Assert.Equal(Theirs, mod.InvokePrefix(mod.NewHarmony(Theirs), null));

        // Rate-limited: one Notification and one Error for both calls.
        Assert.Contains("'olc-unpatchall-null'", Assert.Single(recorder.Notifications, n => n.Contains("olc-unpatchall-null")));
        string error = Assert.Single(recorder.Errors);
        Assert.Equal(UixUnpatchAllScope.Workaround.MistakeMessage(null), error);
    }

    [GameInstalledFact]
    public void Prefix_GateOff_NullIdOnTheirInstance_Unchanged()
    {
        mod.GateOn = false;
        mod.FallbackLogger = capi.Logger;
        Assert.Null(mod.InvokePrefix(mod.NewHarmony(Theirs), null));
        Assert.Empty(recorder.Errors);
    }

    [GameInstalledFact]
    public void Prefix_GateOn_OtherCalls_Unchanged()
    {
        mod.GateOn = true;
        mod.FallbackLogger = capi.Logger;
        Assert.Equal(OwnerA, mod.InvokePrefix(mod.NewHarmony(Theirs), OwnerA));
        Assert.Equal("", mod.InvokePrefix(mod.NewHarmony(Theirs), ""));
        Assert.Null(mod.InvokePrefix(mod.NewHarmony(OwnerA), null));
        Assert.Null(mod.InvokePrefix(mod.NewHarmony("overhaullib:transpilers"), null));
        Assert.Null(mod.InvokePrefix(null, null));
        Assert.Empty(recorder.Errors);
    }

    // ---------- Install ----------

    [GameInstalledFact]
    public void Install_ModNotLoaded_GateOff_NothingPatched_NoLog()
    {
        mod.Install(capi.Logger, true);
        Assert.False(mod.GateOn);
        Assert.Equal(0, mod.OurPrefixCount());
        Assert.Contains(UixUnpatchAllScope.ModId, recorder.ModEnabledQueries);
        Assert.Empty(recorder.Notifications);
        Assert.Empty(recorder.Warnings);
        Assert.Empty(recorder.Errors);
    }

    [GameInstalledFact]
    public void Install_ModLoaded_SwitchOff_GateOff_NothingPatched_LogsOff()
    {
        recorder.EnabledMods.Add(UixUnpatchAllScope.ModId);
        mod.Install(capi.Logger, false);
        Assert.False(mod.GateOn);
        Assert.Equal(0, mod.OurPrefixCount());
        string n = Assert.Single(recorder.Notifications);
        Assert.Contains("off (FixOverhaulLibUnpatchAll is false)", n);
        Assert.Contains(UixUnpatchAllScope.ModId, n);
        Assert.Empty(recorder.Warnings);
        Assert.Empty(recorder.Errors);
    }

    [GameInstalledFact]
    public void Install_ModLoaded_SwitchOn_PatchesOnce_Idempotent()
    {
        recorder.EnabledMods.Add(UixUnpatchAllScope.ModId);
        mod.Install(capi.Logger, true);
        Assert.True(mod.GateOn);
        Assert.Equal(1, mod.OurPrefixCount());
        Assert.True(recorder.Notifications.Any(n => n.Contains($": on for {UixUnpatchAllScope.ModId} {UixWorkaround.UnknownVersion}.")),
            string.Join(" | ", recorder.Notifications));
        Assert.Empty(recorder.Warnings);

        mod.Install(capi.Logger, true);
        mod.Install(capi.Logger, true);
        Assert.True(mod.GateOn);
        Assert.Equal(1, mod.OurPrefixCount());
        Assert.Equal(1, mod.AnyScopePrefixCount());
        Assert.DoesNotContain(recorder.Notifications, n => n.Contains("the prefix is not in place"));
        Assert.Empty(recorder.Warnings);
        Assert.Empty(recorder.Errors);
    }

    [GameInstalledFact]
    public void Install_LaterSessionSwitchOff_KeepsThePrefix_ButTheGateIsOff()
    {
        recorder.EnabledMods.Add(UixUnpatchAllScope.ModId);
        mod.Install(capi.Logger, true);
        Assert.True(mod.GateOn);

        mod.Install(capi.Logger, false);
        Assert.False(mod.GateOn);
        Assert.Equal(1, mod.OurPrefixCount()); // process-lifetime, never removed; it does nothing with the gate off
        Assert.Null(mod.InvokePrefix(mod.NewHarmony(Theirs), null));
    }

    [GameInstalledFact]
    public void Install_NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => mod.Install(null, true));
        Assert.Throws<ArgumentNullException>(() => mod.Install(capi.Logger, null));
    }

    // ---------- End to end with real patches ----------

    [GameInstalledFact]
    public void TheirUnpatchAllNull_WithTheScope_RemovesOnlyTheirPatches()
    {
        recorder.EnabledMods.Add(UixUnpatchAllScope.ModId);
        mod.Install(capi.Logger, true);
        Assert.Equal(1, mod.OurPrefixCount());

        mod.PatchPostfix(OwnerA, Dummy.PostfixAMethod);
        mod.PatchPostfix(OwnerB, Dummy.PostfixBMethod);
        mod.PatchPostfix(Theirs, Dummy.PostfixTheirsMethod);
        Assert.Equal(new[] { OwnerA, OwnerB, Theirs }.OrderBy(o => o), mod.PostfixOwners(Dummy.TargetMethod).OrderBy(o => o));
        Assert.Equal(42, Dummy.Target());
        Assert.Equal((1, 1, 1), Dummy.Counts);

        // Their call, exactly as Overhaul lib legacy compat 1.2.18 makes it on world exit.
        mod.UnpatchAll(mod.NewHarmony(Theirs), null);

        Assert.Equal(new[] { OwnerA, OwnerB }.OrderBy(o => o), mod.PostfixOwners(Dummy.TargetMethod).OrderBy(o => o));
        Assert.Equal(1, mod.OurPrefixCount());
        Assert.Equal(42, Dummy.Target());
        Assert.Equal((2, 2, 1), Dummy.Counts);

        // The workaround reported itself: one Notification (what we did) and one Error (what they do wrong).
        Assert.Single(recorder.Notifications, n => n.Contains("Compat workaround 'olc-unpatchall-null' used for overhaulliblegacycompat"));
        Assert.Equal(UixUnpatchAllScope.Workaround.MistakeMessage(null), Assert.Single(recorder.Errors));
        Assert.Empty(recorder.Warnings);
    }

    [GameInstalledFact]
    public void ExplicitIdUnpatchAll_WithTheScope_RunsUnchanged()
    {
        recorder.EnabledMods.Add(UixUnpatchAllScope.ModId);
        mod.Install(capi.Logger, true);
        mod.PatchPostfix(OwnerA, Dummy.PostfixAMethod);
        mod.PatchPostfix(OwnerB, Dummy.PostfixBMethod);
        mod.PatchPostfix(Theirs, Dummy.PostfixTheirsMethod);

        // Their instance removing another owner by explicit id: not rewritten.
        mod.UnpatchAll(mod.NewHarmony(Theirs), OwnerB);
        Assert.Equal(new[] { OwnerA, Theirs }.OrderBy(o => o), mod.PostfixOwners(Dummy.TargetMethod).OrderBy(o => o));
        // Their own explicit id: removes theirs as written.
        mod.UnpatchAll(mod.NewHarmony(OwnerA), Theirs);
        Assert.Equal(new[] { OwnerA }, mod.PostfixOwners(Dummy.TargetMethod));
        Assert.Equal(1, mod.OurPrefixCount());

        Assert.Empty(recorder.Errors); // nothing was changed, so the workaround did not report itself
        Assert.Equal(42, Dummy.Target());
        Assert.Equal((1, 0, 0), Dummy.Counts);
    }

    // ---------- Dummy target ----------

    /// <summary>A method to patch and a counting postfix per owner.</summary>
    public static class Dummy
    {
        private static int a;
        private static int b;
        private static int theirs;

        public static MethodInfo TargetMethod { get; } = typeof(Dummy).GetMethod(nameof(Target))!;
        public static MethodInfo PostfixAMethod { get; } = typeof(Dummy).GetMethod(nameof(PostfixA))!;
        public static MethodInfo PostfixBMethod { get; } = typeof(Dummy).GetMethod(nameof(PostfixB))!;
        public static MethodInfo PostfixTheirsMethod { get; } = typeof(Dummy).GetMethod(nameof(PostfixTheirs))!;

        public static (int A, int B, int Theirs) Counts => (Volatile.Read(ref a), Volatile.Read(ref b), Volatile.Read(ref theirs));

        public static void Reset()
        {
            a = 0;
            b = 0;
            theirs = 0;
        }

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        public static int Target() => 42;

        public static void PostfixA() => Interlocked.Increment(ref a);

        public static void PostfixB() => Interlocked.Increment(ref b);

        public static void PostfixTheirs() => Interlocked.Increment(ref theirs);
    }

    // ---------- Reflection access ----------

    /// <summary>Reflection access to the scope, ModCompat and the game's Harmony in the loaded mod's context.</summary>
    private sealed class ModUnderTest
    {
        private readonly Type scope;
        private readonly Type modCompat;
        private readonly Type configType;
        private readonly Type harmonyMethodType;
        private readonly Type patchTypeEnum;

        public ModUnderTest()
        {
            var context = new MainMenuApiGuardTests.GameLoadContext(MainMenuApiGuardTests.GameDir);
            context.LoadFromAssemblyPath(MainMenuApiGuardTests.GameLibPath);
            Assembly assembly = context.LoadFromStream(new MemoryStream(WithFreshMvid(File.ReadAllBytes(MainMenuApiGuardTests.FindModAssembly()))));
            ModAssembly = assembly;
            scope = assembly.GetType("BetterUIX.Vanilla.OverhaulLibUnpatchAllScope", throwOnError: true)!;
            modCompat = assembly.GetType("BetterUIX.Compat.ModCompat", throwOnError: true)!;
            configType = assembly.GetType("BetterUIX.Controls.Vanilla.UixVanillaUiConfig", throwOnError: true)!;
            HarmonyAssembly = context.LoadFromAssemblyName(new AssemblyName("0Harmony"));
            HarmonyType = HarmonyAssembly.GetType("HarmonyLib.Harmony", throwOnError: true)!;
            harmonyMethodType = HarmonyAssembly.GetType("HarmonyLib.HarmonyMethod", throwOnError: true)!;
            patchTypeEnum = HarmonyAssembly.GetType("HarmonyLib.HarmonyPatchType", throwOnError: true)!;
            UnpatchAllMethod = HarmonyType.GetMethod("UnpatchAll", Instance, null, new[] { typeof(string) }, null)!;
            Assert.NotNull(UnpatchAllMethod);
            PrefixMethod = scope.GetMethod("Prefix", Static)!;
            Assert.NotNull(PrefixMethod);
            // The mod must bind to this context's Harmony, or its prefix would not apply to UnpatchAllMethod.
            Assert.Same(HarmonyType, PrefixMethod.GetParameters()[0].ParameterType);
        }

        public Assembly HarmonyAssembly { get; }

        public Assembly ModAssembly { get; }

        /// <summary>
        /// The mod's bytes with a new module version id. Other test classes load BetterUIX.dll into their own contexts too, and Harmony
        /// 2.4.2 resolves a stored patch's method by module version id + token (<c>AccessTools.GetMethodByModuleAndToken</c>, a
        /// <c>Parallel.ForEach</c> over every loaded assembly, last match wins): with several copies of one MVID, <c>Patch.PatchMethod</c>
        /// lands on a random copy, and identity checks such as the scope's <c>IsPatched</c> turn nondeterministic. A unique MVID makes this
        /// copy the only match. Only the #GUID heap entry of the module row is changed.
        /// </summary>
        private static byte[] WithFreshMvid(byte[] image)
        {
            using var pe = new PEReader(new MemoryStream(image));
            MetadataReader md = pe.GetMetadataReader();
            GuidHandle handle = md.GetModuleDefinition().Mvid;
            Guid mvid = md.GetGuid(handle);
            int at = pe.PEHeaders.MetadataStartOffset + md.GetHeapMetadataOffset(HeapIndex.Guid) + (MetadataTokens.GetHeapOffset(handle) - 1) * 16;
            Assert.Equal(mvid.ToByteArray(), image.AsSpan(at, 16).ToArray());
            byte[] copy = (byte[])image.Clone();
            Guid.NewGuid().ToByteArray().CopyTo(copy, at);
            return copy;
        }

        public Type HarmonyType { get; }

        public MethodInfo UnpatchAllMethod { get; }

        public MethodInfo PrefixMethod { get; }

        public bool GateOn
        {
            get => (bool)scope.GetField("gateOn", Static)!.GetValue(null)!;
            set => scope.GetField("gateOn", Static)!.SetValue(null, value);
        }

        public object? FallbackLogger
        {
            set => scope.GetField("fallbackLogger", Static)!.SetValue(null, value);
        }

        public void ResetStatics()
        {
            GateOn = false;
            FallbackLogger = null;
            scope.GetField("harmony", Static)!.SetValue(null, null);
        }

        /// <summary>Clears the scope's statics, binds ModCompat to <paramref name="capi"/> and resets its rate limiter.</summary>
        public void Reset(ICoreClientAPI capi)
        {
            ResetStatics();
            modCompat.GetMethod("Init", Static)!.Invoke(null, new object[] { capi, capi.Logger });
            object limiter = modCompat.GetField("Limiter", Static)!.GetValue(null)!;
            limiter.GetType().GetMethod("Reset", BindingFlags.Instance | BindingFlags.Public)!.Invoke(limiter, null);
        }

        public object NewHarmony(string id) => Activator.CreateInstance(HarmonyType, id)!;

        public MethodInfo? Original() => (MethodInfo?)scope.GetMethod("Original", Static)!.Invoke(null, null);

        /// <summary>
        /// <c>Install(logger, config)</c> with the MOD's own <c>UixVanillaUiConfig</c> (the Controls sources are compiled into the mod, so its
        /// type is not the test's): <paramref name="fix"/> is <c>FixOverhaulLibUnpatchAll</c>, null passes a null config.
        /// </summary>
        public void Install(object? logger, bool? fix)
        {
            object? config = null;
            if (fix is bool on)
            {
                config = Activator.CreateInstance(configType)!;
                configType.GetProperty(nameof(UixVanillaUiConfig.FixOverhaulLibUnpatchAll))!.SetValue(config, on);
            }
            try
            {
                scope.GetMethod("Install", Static)!.Invoke(null, new object?[] { logger, config });
            }
            catch (TargetInvocationException ex) when (ex.InnerException is not null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            }
        }

        /// <summary>Runs the production prefix on <paramref name="instance"/> and returns the (possibly rewritten) id.</summary>
        public string? InvokePrefix(object? instance, string? harmonyId)
        {
            object?[] args = { instance, harmonyId };
            PrefixMethod.Invoke(null, args);
            return (string?)args[1];
        }

        public void UnpatchAll(object harmony, string? id) => UnpatchAllMethod.Invoke(harmony, new object?[] { id });

        public void PatchPostfix(string owner, MethodInfo postfix)
        {
            object harmony = NewHarmony(owner);
            object harmonyMethod = Activator.CreateInstance(harmonyMethodType, postfix)!;
            MethodInfo patch = HarmonyType.GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .Where(m => m.Name == "Patch" && m.GetParameters() is { Length: > 1 } ps && ps[0].ParameterType == typeof(MethodBase)
                    && ps.Skip(1).All(p => p.ParameterType == harmonyMethodType))
                .OrderByDescending(m => m.GetParameters().Length)
                .First();
            object?[] args = patch.GetParameters().Select(p => p.Name == "postfix" ? harmonyMethod : null).ToArray();
            args[0] = Dummy.TargetMethod;
            Assert.Contains(harmonyMethod, args);
            patch.Invoke(harmony, args);
        }

        /// <summary>Owner-scoped removal: <c>new Harmony(owner).Unpatch(original, HarmonyPatchType.All, owner)</c>. Never throws.</summary>
        public void UnpatchOwner(MethodBase original, string owner)
        {
            try
            {
                MethodInfo unpatch = HarmonyType.GetMethod("Unpatch", BindingFlags.Instance | BindingFlags.Public, null,
                    new[] { typeof(MethodBase), patchTypeEnum, typeof(string) }, null)!;
                object all = Enum.Parse(patchTypeEnum, "All");
                unpatch.Invoke(NewHarmony(owner), new object?[] { original, all, owner });
            }
            catch (Exception)
            {
                // Clean-up only.
            }
        }

        private object? PatchInfo(MethodBase original)
            => HarmonyType.GetMethod("GetPatchInfo", BindingFlags.Static | BindingFlags.Public)!.Invoke(null, new object[] { original });

        private static IEnumerable<object> Entries(object? info, string kind)
            => info is null ? Enumerable.Empty<object>() : ((IEnumerable)info.GetType().GetField(kind)!.GetValue(info)!).Cast<object>();

        private static string Owner(object patch) => (string)patch.GetType().GetField("owner")!.GetValue(patch)!;

        private static MethodInfo PatchMethodOf(object patch) => (MethodInfo)patch.GetType().GetProperty("PatchMethod")!.GetValue(patch)!;

        public List<string> PostfixOwners(MethodBase original) => Entries(PatchInfo(original), "Postfixes").Select(Owner).ToList();

        /// <summary>Prefixes on <c>UnpatchAll(string)</c> owned by <c>betteruix.vanilla</c> whose method is the scope's prefix.</summary>
        public int OurPrefixCount()
            => Entries(PatchInfo(UnpatchAllMethod), "Prefixes").Count(p => Owner(p) == OurHarmonyId && PatchMethodOf(p) == PrefixMethod);

        /// <summary>Every prefix on <c>UnpatchAll(string)</c> named like the scope's (any copy of the mod): guards the identity check above.</summary>
        public int AnyScopePrefixCount()
            => Entries(PatchInfo(UnpatchAllMethod), "Prefixes").Count(p => PatchMethodOf(p) is { Name: "Prefix" } m
                && m.DeclaringType?.FullName == "BetterUIX.Vanilla.OverhaulLibUnpatchAllScope");
    }

    // ---------- Recording API ----------

    /// <summary>What the fake client API saw.</summary>
    private sealed class Recorder
    {
        public List<string> Notifications { get; } = new();
        public List<string> Warnings { get; } = new();
        public List<string> Errors { get; } = new();
        public HashSet<string> EnabledMods { get; } = new(StringComparer.OrdinalIgnoreCase);
        public List<string> ModEnabledQueries { get; } = new();
    }

    /// <summary>
    /// A client API whose interface-typed getters return recording fakes of their own: the logger's Notification / Warning / Error calls
    /// are recorded, <c>ModLoader.IsModEnabled</c> answers from <see cref="Recorder.EnabledMods"/>, everything else returns default.
    /// </summary>
    public class RecordingApi : DispatchProxy
    {
        private object recorder = null!;

        internal static ICoreClientAPI Create(object recorder)
        {
            ICoreClientAPI api = Create<ICoreClientAPI, RecordingApi>();
            ((RecordingApi)(object)api).recorder = recorder;
            return api;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod is null)
            {
                return null;
            }
            var rec = (Recorder)recorder;
            string name = targetMethod.Name;
            if (targetMethod.DeclaringType?.Name is "ILogger" or "LoggerBase" && args is { Length: > 0 } && args[0] is string format)
            {
                string text = args.Length > 1 && args[1] is object?[] values ? string.Format(format, values) : format;
                lock (rec)
                {
                    switch (name)
                    {
                        case "Notification":
                            rec.Notifications.Add(text);
                            break;
                        case "Warning":
                            rec.Warnings.Add(text);
                            break;
                        case "Error":
                            rec.Errors.Add(text);
                            break;
                    }
                }
            }
            if (name == "IsModEnabled" && args is { Length: > 0 } && args[0] is string modId)
            {
                rec.ModEnabledQueries.Add(modId);
                return rec.EnabledMods.Contains(modId);
            }
            Type type = targetMethod.ReturnType;
            if (type == typeof(void))
            {
                return null;
            }
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            {
                return Array.CreateInstance(type.GetGenericArguments()[0], 0);
            }
            if (type.IsInterface && name.StartsWith("get_", StringComparison.Ordinal))
            {
                object proxy = DispatchProxy.Create(type, typeof(RecordingApi));
                ((RecordingApi)proxy).recorder = recorder;
                return proxy;
            }
            return type.IsValueType ? Activator.CreateInstance(type) : null;
        }
    }
}
