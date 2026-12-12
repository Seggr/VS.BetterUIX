using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The Harmony side of the Gourmand 1.9.7 summary alignment workaround (<c>BetterUIX.Vanilla.GourmandSummaryAlignmentPatch</c>), run
/// against the BUILT mod (<c>BetterUIX.dll</c> in a private <see cref="MainMenuApiGuardTests.GameLoadContext"/>; its types are internal).
/// Every test resets the patch's session flags, binds <c>ModCompat</c> to a recording API / logger (so a <c>ModCompat.Used</c> call would
/// show up as a logged Error) and installs a <c>VanillaUiHost</c> with the recording logger (the patch logs its "unexpected shape"
/// Notification through <c>VanillaUiHost.Current.Logger</c>).
/// <para>
/// Covered: the prefix's count, the postfix's no-op guards (null list, negative state, nothing appended), the appended-count parity
/// and bounds (odd, fewer than 2, more than 64; 64 itself passes the count check), the one-time shape Notification and its reset by
/// <c>Apply</c>, that paddings are never touched and <c>ModCompat.Used</c> never runs on a rejected shape, and <c>Apply</c> when
/// Gourmand is not loaded / its tab type is missing, and the showcase status line (private <c>InventoryView.Describe</c> /
/// <c>Switches</c>, by reflection): "not applied (Gourmand not loaded)" when the key is on and Gourmand is absent.
/// </para>
/// <para>
/// Not covered here: every check after the per-row font check (exact <c>RichTextComponent</c> type vs a subclass, the shared font,
/// the <c>"\n"</c> value suffix, the measured widths, the double-correction guard and "no <c>ModCompat.Used</c> at GUI scale 1"
/// through the patch). They need a real <see cref="CairoFont"/>: every way of obtaining one runs its type initializer, which needs
/// native libcairo-2, which the test host does not load (see <c>UixFontsWithOverrideTests</c>). Row components are therefore
/// uninitialised instances with a null font, which the patch rejects at its first row check; the pure decisions behind those checks
/// (double-correction guard, scale 1) are covered by <see cref="UixGourmandSummaryPaddingTests"/>. Apply's signature checks and the
/// actual Harmony patch need a stand-in <c>Gourmand.Gui.GourmandTab</c> type, which would be visible to <c>AccessTools.TypeByName</c>
/// for the rest of the test run, so they are not covered either. Skipped when the game is not installed.
/// </para>
/// </summary>
public sealed class GourmandSummaryAlignmentPatchTests : IDisposable
{
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private const string RowRejected = "is not a description / value pair of plain rich text components";

    private static readonly Lazy<ModUnderTest> Mod = new(() => new ModUnderTest());

    private readonly ModUnderTest mod;
    private readonly Recorder recorder = new();
    private readonly ICoreClientAPI capi;

    public GourmandSummaryAlignmentPatchTests()
    {
        mod = Mod.Value;
        capi = RecordingApi.Create(recorder);
        mod.Reset(capi, recorder);
    }

    public void Dispose() => mod.ClearHost();

    // ---------- prefix ----------

    [GameInstalledFact]
    public void Prefix_RecordsTheCountBeforeTheCall()
    {
        Assert.Equal(0, mod.Prefix(new List<RichTextComponentBase>()));
        Assert.Equal(3, mod.Prefix(Components(3)));
    }

    [GameInstalledFact]
    public void Prefix_NullList_GivesMinusOne()
    {
        Assert.Equal(-1, mod.Prefix(null));
    }

    // ---------- postfix no-op guards ----------

    [GameInstalledFact]
    public void Postfix_NullListOrNegativeState_DoesNothing()
    {
        mod.Postfix(null, 0);
        mod.Postfix(Components(3), -1);
        AssertNothingLogged();
        Assert.False(mod.LoggedShape);
    }

    [GameInstalledFact]
    public void Postfix_NothingAppended_DoesNothing()
    {
        // Another prefix skipped Gourmand's method: the list is as before.
        List<RichTextComponentBase> list = Components(4);
        mod.Postfix(list, 4);
        AssertNothingLogged();
        Assert.False(mod.LoggedShape);
        AssertPaddingsUntouched(list);
    }

    [GameInstalledFact]
    public void Postfix_AfterFailure_DoesNothing()
    {
        mod.Failed = true;
        mod.Postfix(Components(3), 0);
        AssertNothingLogged();
        Assert.False(mod.LoggedShape);
    }

    // ---------- appended-count parity and bounds ----------

    [GameInstalledFact]
    public void Postfix_OneAppended_UnexpectedShape()
    {
        AssertCountRejected(before: 2, appended: 1);
    }

    [GameInstalledFact]
    public void Postfix_OddAppended_UnexpectedShape()
    {
        AssertCountRejected(before: 0, appended: 3);
    }

    [GameInstalledFact]
    public void Postfix_OddAppendedNearTheCap_UnexpectedShape()
    {
        AssertCountRejected(before: 5, appended: 63);
    }

    [GameInstalledFact]
    public void Postfix_MoreThan64Appended_UnexpectedShape()
    {
        AssertCountRejected(before: 1, appended: 66);
    }

    [GameInstalledFact]
    public void Postfix_FewerThanBefore_UnexpectedShape()
    {
        // The list shrank (a negative "appended" count): never treated as rows.
        List<RichTextComponentBase> list = Components(2);
        mod.Postfix(list, 4);
        string note = Assert.Single(recorder.Notifications);
        Assert.Contains("(-2 components appended)", note);
        AssertPaddingsUntouched(list);
    }

    [GameInstalledFact]
    public void Postfix_EvenAppendedWithinTheCap_PassesTheCountCheck()
    {
        foreach (int appended in new[] { 2, 10, 64 })
        {
            mod.Reset(capi, recorder);
            List<RichTextComponentBase> list = Components(3 + appended);
            mod.Postfix(list, 3);
            string note = Assert.Single(recorder.Notifications);
            Assert.DoesNotContain("components appended", note);
            Assert.Contains($"row 0 {RowRejected}", note);
            AssertPaddingsUntouched(list);
            Assert.Empty(recorder.Errors);
        }
    }

    // ---------- row checks (all reached with a null font, see the class summary) ----------

    [GameInstalledFact]
    public void Postfix_NonRichTextComponents_RowRejected()
    {
        var list = new List<RichTextComponentBase> { Uninit<ClearFloatTextComponent>(), Uninit<ClearFloatTextComponent>() };
        mod.Postfix(list, 0);
        Assert.Contains($"row 0 {RowRejected}", Assert.Single(recorder.Notifications));
        Assert.Empty(recorder.Errors);
    }

    [GameInstalledFact]
    public void Postfix_SubclassedRichTextComponent_RowRejected()
    {
        List<RichTextComponentBase> list = new() { Uninit<LinkTextComponent>(), Rich(6) }; // index 1: padding 5 + 1
        mod.Postfix(list, 0);
        Assert.Contains($"row 0 {RowRejected}", Assert.Single(recorder.Notifications));
        AssertPaddingsUntouched(list);
    }

    [GameInstalledFact]
    public void Postfix_NullEntries_RowRejected_NoException()
    {
        var list = new List<RichTextComponentBase> { null!, null! };
        mod.Postfix(list, 0);
        Assert.Contains($"row 0 {RowRejected}", Assert.Single(recorder.Notifications));
        Assert.False(mod.Failed);
        Assert.Empty(recorder.Warnings);
    }

    // ---------- the shape Notification ----------

    [GameInstalledFact]
    public void UnexpectedShape_IsLoggedOncePerSession_AgainAfterApply()
    {
        mod.Postfix(Components(3), 0);
        mod.Postfix(Components(5), 0);
        mod.Postfix(Components(2), 0);
        string note = Assert.Single(recorder.Notifications);
        Assert.StartsWith("[BetterUIX] Gourmand summary alignment workaround: Gourmand's summary is not laid out as in Gourmand 1.9.7 (", note);
        Assert.EndsWith("); left unchanged.", note);
        Assert.Contains("(3 components appended)", note);
        Assert.True(mod.LoggedShape);

        // Apply starts a new session (Gourmand not loaded here: nothing is patched, the flags are cleared).
        Assert.Null(mod.Apply(capi, recorder));
        Assert.False(mod.LoggedShape);
        mod.Postfix(Components(1), 0);
        Assert.Equal(2, recorder.Notifications.Count);
    }

    [GameInstalledFact]
    public void UnexpectedShape_IsNotAnError_AndNeverCallsModCompatUsed()
    {
        mod.Postfix(Components(3), 0);
        mod.Reset(capi, recorder, clearRecorder: false);
        mod.Postfix(Components(4), 0);
        Assert.Equal(2, recorder.Notifications.Count);
        Assert.Empty(recorder.Errors);
        Assert.Empty(recorder.Warnings);
        Assert.DoesNotContain(recorder.Notifications, n => n.Contains("gourmand-summary-padding-scale"));
    }

    [GameInstalledFact]
    public void UnexpectedShape_WithoutHost_DoesNotThrow()
    {
        mod.ClearHost();
        List<RichTextComponentBase> list = Components(3);
        mod.Postfix(list, 0);
        Assert.True(mod.LoggedShape);
        Assert.False(mod.Failed);
        AssertPaddingsUntouched(list);
    }

    // ---------- Apply ----------

    [GameInstalledFact]
    public void Apply_GourmandNotLoaded_ReturnsNull_PatchesNothing_ClearsSessionFlags()
    {
        mod.Failed = true;
        mod.LoggedShape = true;
        recorder.EnabledMods.Clear();

        Assert.Null(mod.Apply(capi, recorder));

        Assert.False(mod.Failed);
        Assert.False(mod.LoggedShape);
        Assert.Empty(mod.PatchedMethods);
        Assert.Empty(recorder.Warnings);
        Assert.Contains("gourmand", recorder.ModEnabledQueries, StringComparer.OrdinalIgnoreCase);
    }

    [GameInstalledFact]
    public void Apply_GourmandLoaded_TabTypeMissing_WarnsAndReturnsNull()
    {
        recorder.EnabledMods.Add("gourmand");
        mod.InitModCompat(capi, recorder);

        Assert.Null(mod.Apply(capi, recorder));

        string warning = Assert.Single(recorder.Warnings);
        Assert.Equal("[BetterUIX] Gourmand summary alignment workaround: Gourmand.Gui.GourmandTab.AddGourmandSummary was not found in "
            + "Gourmand; its summary stays as Gourmand draws it.", warning);
        Assert.Empty(mod.PatchedMethods);
        Assert.Empty(recorder.Errors);
    }

    [GameInstalledFact]
    public void Workaround_Descriptor_NamesGourmand197()
    {
        object workaround = mod.Workaround;
        Type t = workaround.GetType();
        Assert.Equal("gourmand-summary-padding-scale", t.GetProperty("Id")!.GetValue(workaround));
        Assert.Equal("gourmand", t.GetProperty("OffendingModId")!.GetValue(workaround));
        Assert.Equal("1.9.7", t.GetProperty("FoundInVersion")!.GetValue(workaround));
        Assert.Contains("PaddingRight", (string)t.GetProperty("TheirMistake")!.GetValue(workaround)!);
        Assert.Contains("PaddingRight", (string)t.GetProperty("OurWorkaround")!.GetValue(workaround)!);
    }

    // ---------- showcase status (InventoryView.Describe, private, reached by reflection) ----------

    private const string Key = "FixGourmandSummaryAlignment";

    [GameInstalledFact]
    public void ShowcaseStatus_KeyOn_GourmandAbsent_NotApplied()
    {
        recorder.EnabledMods.Clear();
        mod.InitModCompat(capi, recorder);
        Assert.Equal("not applied (Gourmand not loaded)", mod.Describe(Key, true, new[] { mod.PatchName }, withHost: true));
    }

    [GameInstalledFact]
    public void ShowcaseStatus_KeyOn_GourmandLoaded_ReportsThePatch()
    {
        recorder.EnabledMods.Add("gourmand");
        mod.InitModCompat(capi, recorder);
        Assert.Equal("true (not patched, see client log)", mod.Describe(Key, true, new[] { mod.PatchName }, withHost: true));
        mod.MarkApplied(mod.PatchName);
        Assert.Equal("true (patched)", mod.Describe(Key, true, new[] { mod.PatchName }, withHost: true));
    }

    [GameInstalledFact]
    public void ShowcaseStatus_KeyOff_Or_NoHost_TakesPrecedence()
    {
        recorder.EnabledMods.Clear();
        mod.InitModCompat(capi, recorder);
        Assert.Equal("false (vanilla UI)", mod.Describe(Key, false, new[] { mod.PatchName }, withHost: true));
        Assert.Equal("unknown (vanilla UI replacement not running)", mod.Describe(Key, true, new[] { mod.PatchName }, withHost: false));
        Assert.Equal("unknown (vanilla UI replacement not running)", mod.Describe(Key, null, new[] { mod.PatchName }, withHost: true));
    }

    [GameInstalledFact]
    public void ShowcaseStatus_OtherKeys_IgnoreGourmand()
    {
        recorder.EnabledMods.Clear();
        mod.InitModCompat(capi, recorder);
        Assert.Equal("true (not patched, see client log)", mod.Describe("ReplaceIngameError", true, new[] { "x" }, withHost: true));
    }

    [GameInstalledFact]
    public void ShowcaseSwitches_ListTheGourmandKey()
    {
        Assert.Contains((Key, (bool?)true, mod.PatchName), mod.Switches());
    }

    // ---------- helpers ----------

    private void AssertCountRejected(int before, int appended)
    {
        List<RichTextComponentBase> list = Components(before + appended);
        mod.Postfix(list, before);
        string note = Assert.Single(recorder.Notifications);
        Assert.Contains($"({appended} components appended)", note);
        Assert.True(mod.LoggedShape);
        Assert.False(mod.Failed);
        AssertPaddingsUntouched(list);
        Assert.Empty(recorder.Errors);
        Assert.Empty(recorder.Warnings);
    }

    private void AssertNothingLogged()
    {
        Assert.Empty(recorder.Notifications);
        Assert.Empty(recorder.Warnings);
        Assert.Empty(recorder.Errors);
    }

    /// <summary>Each component's PaddingRight is still the 5 + index it was created with.</summary>
    private static void AssertPaddingsUntouched(List<RichTextComponentBase> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] is RichTextComponent { } c && c.GetType() == typeof(RichTextComponent))
            {
                Assert.Equal(5.0 + i, c.PaddingRight);
            }
        }
    }

    /// <summary><paramref name="count"/> uninitialised plain rich text components with PaddingRight 5, 6, 7, ...</summary>
    private static List<RichTextComponentBase> Components(int count)
        => Enumerable.Range(0, count).Select(i => (RichTextComponentBase)Rich(5.0 + i)).ToList();

    private static RichTextComponent Rich(double paddingRight)
    {
        var c = Uninit<RichTextComponent>();
        c.PaddingRight = paddingRight;
        return c;
    }

    private static T Uninit<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

    /// <summary>Reflection access to the patch and the statics around it in the loaded mod.</summary>
    private sealed class ModUnderTest
    {
        private readonly Type patch;
        private readonly Type host;
        private readonly Type modCompat;
        private readonly Type configType;
        private readonly Type harmonyType;
        private readonly Type inventoryView;
        private object? harmony;

        public ModUnderTest()
        {
            var context = new MainMenuApiGuardTests.GameLoadContext(MainMenuApiGuardTests.GameDir);
            context.LoadFromAssemblyPath(MainMenuApiGuardTests.GameLibPath);
            Assembly assembly = context.LoadFromAssemblyPath(MainMenuApiGuardTests.FindModAssembly());
            patch = assembly.GetType("BetterUIX.Vanilla.GourmandSummaryAlignmentPatch", throwOnError: true)!;
            host = assembly.GetType("BetterUIX.Vanilla.VanillaUiHost", throwOnError: true)!;
            modCompat = assembly.GetType("BetterUIX.Compat.ModCompat", throwOnError: true)!;
            configType = assembly.GetType("BetterUIX.Controls.Vanilla.UixVanillaUiConfig", throwOnError: true)!;
            inventoryView = assembly.GetType("BetterUIX.Showcase.Views.InventoryView", throwOnError: true)!;
            harmonyType = context.LoadFromAssemblyName(new AssemblyName("0Harmony")).GetType("HarmonyLib.Harmony", throwOnError: true)!;
            // The patch's parameter must be the shared API's list type, or the List<RichTextComponentBase> passed here would not bind.
            Assert.Equal(typeof(List<RichTextComponentBase>), patch.GetMethod("Postfix", Static)!.GetParameters()[0].ParameterType);
        }

        public bool Failed
        {
            get => (bool)patch.GetField("failed", Static)!.GetValue(null)!;
            set => patch.GetField("failed", Static)!.SetValue(null, value);
        }

        public bool LoggedShape
        {
            get => (bool)patch.GetField("loggedShape", Static)!.GetValue(null)!;
            set => patch.GetField("loggedShape", Static)!.SetValue(null, value);
        }

        public object Workaround => patch.GetField("Workaround", Static)!.GetValue(null)!;

        public string PatchName => (string)patch.GetField("Name", Static)!.GetValue(null)!;

        /// <summary><c>InventoryView.Describe(key, on, patches, host)</c> with the current host or none.</summary>
        public string Describe(string key, bool? on, string[] patches, bool withHost)
        {
            object? current = withHost ? host.GetProperty("Current", Static)!.GetValue(null) : null;
            Assert.True(!withHost || current is not null, "no host installed");
            return (string)inventoryView.GetMethod("Describe", Static)!.Invoke(null, new object?[] { key, on, patches, current })!;
        }

        /// <summary>(key, on, first patch name) of <c>InventoryView.Switches(default config)</c>.</summary>
        public List<(string Key, bool? On, string Patch)> Switches()
        {
            object config = Activator.CreateInstance(configType)!;
            var result = new List<(string, bool?, string)>();
            foreach (object entry in (IEnumerable)inventoryView.GetMethod("Switches", Static)!.Invoke(null, new[] { config })!)
            {
                Type t = entry.GetType();
                string[] patches = (string[])t.GetField("Item3")!.GetValue(entry)!;
                result.Add(((string)t.GetField("Item1")!.GetValue(entry)!, (bool?)t.GetField("Item2")!.GetValue(entry), patches.FirstOrDefault() ?? ""));
            }
            return result;
        }

        /// <summary>Adds <paramref name="name"/> to the current host's applied patch list.</summary>
        public void MarkApplied(string name)
        {
            object current = host.GetProperty("Current", Static)!.GetValue(null)!;
            ((List<string>)host.GetField("applied", Instance)!.GetValue(current)!).Add(name);
        }

        /// <summary>Clears the patch flags, binds ModCompat to <paramref name="capi"/> and installs a host logging to the recorder.</summary>
        public void Reset(ICoreClientAPI capi, Recorder recorder, bool clearRecorder = true)
        {
            if (clearRecorder)
            {
                recorder.Clear();
            }
            Failed = false;
            LoggedShape = false;
            InitModCompat(capi, recorder);
            object config = Activator.CreateInstance(configType)!;
            object hostInstance = Activator.CreateInstance(host, Instance, null, new object[] { capi, capi.Logger, config }, null)!;
            host.GetProperty("Current", Static)!.SetValue(null, hostInstance);
            // Nothing is ever patched by these tests (Apply returns before Harmony.Patch), so one instance is reused.
            harmony ??= Activator.CreateInstance(harmonyType, "betteruix.tests.gourmand-summary")!;
        }

        public void InitModCompat(ICoreClientAPI capi, Recorder recorder)
            => modCompat.GetMethod("Init", Static)!.Invoke(null, new object[] { capi, capi.Logger });

        public void ClearHost() => host.GetProperty("Current", Static)!.SetValue(null, null);

        public int Prefix(List<RichTextComponentBase>? list)
        {
            object?[] args = { list, 0 };
            patch.GetMethod("Prefix", Static)!.Invoke(null, args);
            return (int)args[1]!;
        }

        public void Postfix(List<RichTextComponentBase>? list, int state)
        {
            try
            {
                patch.GetMethod("Postfix", Static)!.Invoke(null, new object?[] { list, state });
            }
            catch (TargetInvocationException ex) when (ex.InnerException is not null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            }
        }

        public MethodBase? Apply(ICoreClientAPI capi, Recorder recorder)
            => (MethodBase?)patch.GetMethod("Apply", Static)!.Invoke(null, new object[] { harmony!, capi.Logger, capi });

        public IEnumerable<MethodBase> PatchedMethods
            => ((IEnumerable)harmonyType.GetMethod("GetPatchedMethods", Instance)!.Invoke(harmony, null)!).Cast<MethodBase>().ToList();
    }

    /// <summary>What the fake client API saw.</summary>
    private sealed class Recorder
    {
        public List<string> Notifications { get; } = new();
        public List<string> Warnings { get; } = new();
        public List<string> Errors { get; } = new();
        public HashSet<string> EnabledMods { get; } = new(StringComparer.OrdinalIgnoreCase);
        public List<string> ModEnabledQueries { get; } = new();

        public void Clear()
        {
            Notifications.Clear();
            Warnings.Clear();
            Errors.Clear();
            EnabledMods.Clear();
            ModEnabledQueries.Clear();
        }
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
