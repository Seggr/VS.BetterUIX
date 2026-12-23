using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Runtime.Loader;
using BetterUIX.Controls.Core;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Guard against the main-menu crash class (two in-game crashes: <c>MainMenuInputAPI.MouseButton</c> throws
/// <see cref="NotImplementedException"/>). Reflects over the SHIPPING game assembly: every member of the main-menu API types
/// (<c>Vintagestory.Client.Gui.MainMenu*API</c>) whose implementation throws <see cref="NotImplementedException"/> is mapped back to
/// the interface member it implements (e.g. <c>IInputAPI.get_MouseButton</c>); then the IL of BetterUIX.Controls and the BetterUIX mod
/// is scanned for direct calls to those interface members. A call site outside <see cref="UixSafeApi"/> / <c>MainMenuApiFixes</c> /
/// <see cref="Allowlist"/> fails the test. Skipped when the game is not installed.
/// </summary>
public sealed class MainMenuApiGuardTests
{
    private const string GameNamespace = "Vintagestory.Client.Gui";

    /// <summary>The game install (same rule as Directory.Build.props: VINTAGE_STORY, else the default install).</summary>
    internal static string GameDir => Environment.GetEnvironmentVariable("VINTAGE_STORY") is { Length: > 0 } dir ? dir : @"A:\Vintagestory-1.22.8";

    internal static string GameLibPath => Path.Combine(GameDir, "VintagestoryLib.dll");

    /// <summary>Types whose call sites are the sanctioned wrappers (full names; nested / compiler-generated types included).</summary>
    private static readonly string[] SanctionedTypes =
    {
        "BetterUIX.Controls.Core.UixSafeApi",
        "BetterUIX.Vanilla.MainMenu.MainMenuApiFixes",
    };

    /// <summary>
    /// Types (full name, or a namespace prefix ending in '.') that only ever run in a world, never on the main menu, with the reason.
    /// Never add a type that can run on the menu: fix the call (UixSafeApi or a guard) instead.
    /// </summary>
    private static readonly Dictionary<string, string> InGameOnlyTypes = new(StringComparer.Ordinal)
    {
        ["BetterUIX.BetterUixModSystem"] = "ModSystem StartClientSide / chat commands: in game only (the menu runs MainMenuHost)",
        ["BetterUIX.Showcase."] = "showcase dialog: opened by an in-game hotkey only",
        ["BetterUIX.Vanilla.ChatDialogPatch"] = "in-game chat dialog patch (theme recompose of the open chat dialog)",
        ["BetterUIX.Vanilla.IngameErrorPatch"] = "in-game HUD patch",
        ["BetterUIX.Vanilla.HudPlacementProbe"] = "in-game HUD only: read by BlockInfoHudPatch (block info HUD) and UixHotbarHud",
        ["BetterUIX.Vanilla.LegacyRestyle"] = "restyles opened in-game dialogs",
        ["BetterUIX.Vanilla.LegacyStatbarPatch"] = "in-game HUD patch",
        ["BetterUIX.Vanilla.NutritionBarPatch"] = "in-game HUD patch",
        ["BetterUIX.Vanilla.CinematicHudFadePatch"] =
            "in-game HUD patch (applied and reset by VanillaUiHost, which BetterUixModSystem starts in a world only)",
        ["BetterUIX.Vanilla.CinematicChatFadePatch"] =
            "in-game HudDialogChat patch (applied and reset by VanillaUiHost, which BetterUixModSystem starts in a world only)",
        ["BetterUIX.Vanilla.CinematicTitleCardPatch"] =
            "in-game title card HUD (applied and reset by VanillaUiHost, which BetterUixModSystem starts in a world only; uses the api captured in Apply)",
        ["BetterUIX.Vanilla.CinematicTransitionPatch"] =
            "in-game fade / letterbox ticker (registered in Apply and unregistered in Reset, both called only by VanillaUiHost, which BetterUixModSystem starts in a world only)",
        ["BetterUIX.Vanilla.PauseMenuPatch"] =
            "patches only the in-game GuiDialogEscapeMenu (DeclaredMethod on that type); its hooks never run on the main menu",
        ["BetterUIX.Vanilla.VanillaDialogPatchKit"] = "in-game dialog patches",
        ["BetterUIX.Vanilla.UixCharacterCreationDialog"] = "in-game dialog",
        ["BetterUIX.Vanilla.UixCharacterStatsDrawer"] = "in-game dialog",
        ["BetterUIX.Vanilla.UixCharacterWindow"] = "in-game dialog",
        ["BetterUIX.Vanilla.CombatOverhaulArmorTab"] =
            "native Combat Overhaul Armor tab of the in-game character window: composed only from UixCharacterWindow",
        ["BetterUIX.Vanilla.UixDeathScreen"] = "in-game dialog",
        ["BetterUIX.Vanilla.UixEntityPortraitElement"] = "in-game character window element",
        ["BetterUIX.Vanilla.UixHandbookDialog"] = "in-game dialog",
        ["BetterUIX.Vanilla.HandbookLoadWatcher"] =
            "in-game handbook only: RegisterRenderer runs in Watch, called solely from HandbookDialogPatch.OverviewPrefix on an open GuiDialogHandbook; "
            + "UnregisterRenderer only after that registration (Finish / Reset via VanillaUiHost, which BetterUixModSystem starts in a world only)",
        ["BetterUIX.Vanilla.EvenBetterHandbook."] =
            "EvenBetterHandbook skin: started only from BetterUixModSystem.StartClientSide (in-world client session, never the main menu) "
            + "and ended by its Dispose; every type in the namespace is reached only from that session (EvenBetterHandbook's presenter "
            + "callbacks, its Changed event, LevelFinalize / LeftWorld and the handbook window)",
        ["BetterUIX.Vanilla.UixHotbarHud"] = "in-game HUD",
        ["BetterUIX.Vanilla.UixMachineDialogs"] = "in-game block-entity dialogs",
        ["BetterUIX.Vanilla.UixSpawnerDialog"] = "in-game dialog",
        ["BetterUIX.Vanilla.UixTextDialogs"] = "in-game dialogs",
        ["BetterUIX.Vanilla.UixTraderDialogs"] = "in-game dialogs",
        ["BetterUIX.Vanilla.UixWaypointDialogs"] = "in-game dialogs",
        ["BetterUIX.Controls.Controls.UixSlotGridRenderer"] = "item slots: in-game inventories only",
    };

    /// <summary>Explicitly allowed call sites: "Declaring.Type::Method -> Interface.member", each with the reason it is safe on the menu.</summary>
    private static readonly Dictionary<string, string> Allowlist = new(StringComparer.Ordinal)
    {
        ["BetterUIX.Vanilla.UixSettingsPages::Interface -> Vintagestory.API.Client.ICoreClientAPI.get_World"] =
            "read only when handler.IsIngame (short-circuit guard)",
        ["BetterUIX.Controls.Rendering.SdfShapeRenderer::DrawCore -> Vintagestory.API.Client.IRenderAPI.get_CurrentModelviewMatrix"] =
            "uses runtime.Api: MainMenuUixRuntime.MenuRenderProxy answers it on the menu",
        ["BetterUIX.Controls.Rendering.SdfShapeRenderer::DrawCore -> Vintagestory.API.Client.IRenderAPI.get_CurrentProjectionMatrix"] =
            "uses runtime.Api: MainMenuUixRuntime.MenuRenderProxy answers it on the menu",
        ["BetterUIX.Controls.Rendering.SdfShapeRenderer::LoadShader -> Vintagestory.API.Client.ICoreClientAPI.get_Shader"] =
            "uses runtime.Api: MainMenuUixRuntime.MenuApiProxy answers it on the menu (MenuShaderApi)",
        ["BetterUIX.Api.BetterUixApi::Push -> Vintagestory.API.Common.IEventAPI.PushEvent"] =
            "only reachable after BetterUixApi.Start, which runs in BetterUixModSystem.StartClientSide (in-world client API, never main menu)",
        ["BetterUIX.Api.UixApiEventBus::.ctor -> Vintagestory.API.Common.IEventAPI.RegisterEventBusListener"] =
            "only reachable after BetterUixApi.Start, which runs in BetterUixModSystem.StartClientSide (in-world client API, never main menu)",
        ["BetterUIX.Vanilla.TitleBarMovablePatch::RegisterReserveQuery -> Vintagestory.API.Common.IEventAPI.RegisterEventBusListener"] =
            "only called by VanillaUiHost.Start, which BetterUixModSystem.StartClientSide runs in a world only (in-world client API, never main menu)",
    };

    [GameInstalledFact]
    public void MainMenuApi_ThrowingMembers_AreFound()
    {
        Dictionary<MethodKey, string> throwing = GameScan.Instance.ThrowingInterfaceMembers;

        // The member behind both crashes must be detected, or the guard is blind.
        Assert.True(throwing.ContainsValue("Vintagestory.API.Client.IInputAPI.get_MouseButton"),
            $"IInputAPI.get_MouseButton not detected. Types: {string.Join(", ", GameScan.Instance.MainMenuApiTypes)}; load failures: "
            + string.Join("; ", GameScan.Instance.LoadFailures.Take(5)));
        // And a member that works on the menu must not be.
        Assert.DoesNotContain(throwing.Values, v => v == "Vintagestory.API.Client.IInputAPI.get_MouseX");
    }

    [GameInstalledFact]
    public void BetterUix_NeverCallsThrowingMainMenuApiMembers_OutsideSanctionedWrappers()
    {
        GameScan scan = GameScan.Instance;
        Assert.NotEmpty(scan.ThrowingInterfaceMembers);

        var offenders = new SortedSet<string>(StringComparer.Ordinal);
        var sanctionedSeen = new HashSet<string>(StringComparer.Ordinal);
        var allowlistUsed = new HashSet<string>(StringComparer.Ordinal);
        foreach (Assembly assembly in scan.ScannedAssemblies)
        {
            foreach ((MethodBase caller, string member) in scan.CallSites(assembly))
            {
                Type? owner = caller.DeclaringType;
                if (owner is not null && IsSanctioned(owner))
                {
                    sanctionedSeen.Add($"{assembly.GetName().Name}|{member}");
                    continue;
                }
                string site = $"{Describe(caller)} -> {member}";
                string? inGameKey = owner is null ? null : InGameOnlyKey(owner);
                if (inGameKey is not null)
                {
                    allowlistUsed.Add(inGameKey);
                    continue;
                }
                if (Allowlist.ContainsKey(site))
                {
                    allowlistUsed.Add(site);
                    continue;
                }
                offenders.Add($"[{assembly.GetName().Name}] {site}");
            }
        }

        // Positive control: the scan must see UixSafeApi's own (sanctioned) MouseButton read in both assemblies, or it is blind.
        foreach (Assembly assembly in scan.ScannedAssemblies)
        {
            Assert.True(sanctionedSeen.Contains($"{assembly.GetName().Name}|Vintagestory.API.Client.IInputAPI.get_MouseButton"),
                $"Scan did not see UixSafeApi's MouseButton read in {assembly.GetName().Name}; unresolved call tokens: "
                + string.Join("; ", GameScan.Unresolved.Take(10)));
        }
        Assert.True(GameScan.Unresolved.Count == 0, $"{GameScan.Unresolved.Count} unresolved: " + string.Join("\n", GameScan.Unresolved.Distinct().Take(20)));

        Assert.True(offenders.Count == 0,
            $"{offenders.Count} call site(s) reach main-menu API members that throw NotImplementedException on the menu "
            + "(route them through UixSafeApi / guard them, or allowlist with a reason if provably in-game only):\n"
            + string.Join("\n", offenders));

        string[] stale = Allowlist.Keys.Concat(InGameOnlyTypes.Keys).Where(k => !allowlistUsed.Contains(k)).ToArray();
        Assert.True(stale.Length == 0, "Stale allowlist entries (no such call site any more):\n" + string.Join("\n", stale));
    }

    private static string? InGameOnlyKey(Type type)
    {
        Type outer = type;
        while (outer.DeclaringType is not null)
        {
            outer = outer.DeclaringType;
        }
        string name = outer.FullName ?? "";
        return InGameOnlyTypes.Keys.FirstOrDefault(k => k.EndsWith('.') ? name.StartsWith(k, StringComparison.Ordinal) : name == k);
    }

    private static bool IsSanctioned(Type type)
    {
        for (Type? t = type; t is not null; t = t.DeclaringType)
        {
            if (t.FullName is { } name && SanctionedTypes.Contains(name))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>"Outer.Type::Method" with compiler-generated nesting (lambdas, iterators, local functions) folded into the user method.</summary>
    internal static string Describe(MethodBase method)
    {
        Type? type = method.DeclaringType;
        string name = method.Name;
        while (type is not null && type.IsNested && type.Name.Contains('<'))
        {
            // <Method>d__3 / <>c__DisplayClass5_0 / <>c: keep the outer type; the user method name is in the generated names.
            if (type.Name.StartsWith("<", StringComparison.Ordinal) && !type.Name.StartsWith("<>", StringComparison.Ordinal))
            {
                name = type.Name[1..type.Name.IndexOf('>')];
            }
            type = type.DeclaringType;
        }
        if (name.StartsWith("<", StringComparison.Ordinal) && name.IndexOf('>') > 1)
        {
            name = name[1..name.IndexOf('>')];
        }
        return $"{type?.FullName}::{name}";
    }

    internal readonly record struct MethodKey(Module Module, int Token)
    {
        public static MethodKey Of(MethodBase m) => new(m.Module, m.MetadataToken);
    }

    /// <summary>Loads the game and the mod once (shared by the tests) in a private load context.</summary>
    internal sealed class GameScan
    {
        private static readonly Lazy<GameScan> Lazy = new(() => new GameScan());
        private static readonly Dictionary<short, OpCode> OneByte = new();
        private static readonly Dictionary<short, OpCode> TwoByte = new();

        static GameScan()
        {
            foreach (FieldInfo field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.GetValue(null) is OpCode op)
                {
                    (op.Size == 1 ? OneByte : TwoByte)[(short)(op.Value & 0xFF)] = op;
                }
            }
        }

        public static GameScan Instance => Lazy.Value;

        /// <summary>Interface member (and the throwing concrete member itself) -> "Interface.FullName.member" description.</summary>
        public Dictionary<MethodKey, string> ThrowingInterfaceMembers { get; } = new();

        public List<Assembly> ScannedAssemblies { get; } = new();

        /// <summary>The game types inspected (diagnostics).</summary>
        public List<string> MainMenuApiTypes { get; } = new();

        /// <summary>Game types that could not be inspected (diagnostics).</summary>
        public List<string> LoadFailures { get; } = new();

        /// <summary>Call tokens that could not be resolved (a blind spot of the scan; diagnostics).</summary>
        public static List<string> Unresolved { get; } = new();

        private bool IsMainMenuApiType(Type type)
        {
            try
            {
                // Name first: Namespace of a nested type loads its enclosing type (and that type's dependencies).
                return !type.IsNested && type.Name.StartsWith("MainMenu", StringComparison.Ordinal)
                    && type.Name.EndsWith("API", StringComparison.OrdinalIgnoreCase) && !type.IsInterface
                    && type.Namespace == GameNamespace;
            }
            catch (Exception ex) when (ex is TypeLoadException or FileNotFoundException or FileLoadException)
            {
                LoadFailures.Add($"{type.Name}: {ex.Message}");
                return false;
            }
        }

        private GameScan()
        {
            var context = new GameLoadContext(GameDir);
            Assembly game = context.LoadFromAssemblyPath(GameLibPath);

            foreach (Type type in SafeTypes(game))
            {
                if (!IsMainMenuApiType(type))
                {
                    continue;
                }
                MainMenuApiTypes.Add(type.FullName!);
                foreach (Type iface in type.GetInterfaces())
                {
                    InterfaceMapping map = type.GetInterfaceMap(iface);
                    for (int i = 0; i < map.InterfaceMethods.Length; i++)
                    {
                        MethodInfo target = map.TargetMethods[i];
                        if (ThrowsNotImplemented(target))
                        {
                            MethodInfo member = map.InterfaceMethods[i];
                            string description = $"{iface.FullName}.{member.Name}";
                            ThrowingInterfaceMembers[MethodKey.Of(member)] = description;
                            ThrowingInterfaceMembers[MethodKey.Of(target)] = $"{target.DeclaringType?.FullName}.{target.Name}";
                        }
                    }
                }
            }

            ScannedAssemblies.Add(typeof(UixSafeApi).Assembly);
            string mod = FindModAssembly();
            ScannedAssemblies.Add(context.LoadFromAssemblyPath(mod));
        }

        /// <summary>Every (caller, member) where <paramref name="assembly"/>'s IL calls / loads a throwing member.</summary>
        public IEnumerable<(MethodBase Caller, string Member)> CallSites(Assembly assembly)
        {
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static
                | BindingFlags.DeclaredOnly;
            foreach (Type type in SafeTypes(assembly))
            {
                var methods = new List<MethodBase>();
                try
                {
                    methods.AddRange(type.GetMethods(all));
                    methods.AddRange(type.GetConstructors(all));
                }
                catch (Exception ex) when (ex is TypeLoadException or FileNotFoundException or FileLoadException)
                {
                    continue;
                }
                foreach (MethodBase method in methods)
                {
                    foreach (MethodBase callee in Callees(method))
                    {
                        if (ThrowingInterfaceMembers.TryGetValue(MethodKey.Of(callee), out string? member))
                        {
                            yield return (method, member);
                        }
                    }
                }
            }
        }

        private static IEnumerable<Type> SafeTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                return ex.Types.OfType<Type>();
            }
        }

        private static bool ThrowsNotImplemented(MethodInfo method)
        {
            byte[]? il = Body(method);
            if (il is null)
            {
                return false;
            }
            bool pending = false;
            foreach ((OpCode op, int operand) in Decode(il))
            {
                if (pending && op == OpCodes.Throw)
                {
                    return true;
                }
                pending = op == OpCodes.Newobj && Resolve(method, operand)?.DeclaringType == typeof(NotImplementedException);
            }
            return false;
        }

        private static IEnumerable<MethodBase> Callees(MethodBase method)
        {
            byte[]? il = Body(method);
            if (il is null)
            {
                yield break;
            }
            foreach ((OpCode op, int operand) in Decode(il))
            {
                if (op.OperandType == OperandType.InlineMethod && Resolve(method, operand) is { } callee)
                {
                    yield return callee;
                }
            }
        }

        private static byte[]? Body(MethodBase method)
        {
            try
            {
                return method.GetMethodBody()?.GetILAsByteArray();
            }
            catch (Exception ex) when (ex is TypeLoadException or FileNotFoundException or FileLoadException or BadImageFormatException)
            {
                return null;
            }
        }

        private static MethodBase? Resolve(MethodBase context, int token)
        {
            try
            {
                Type[]? typeArgs = context.DeclaringType is { IsGenericType: true } t ? t.GetGenericArguments() : null;
                Type[]? methodArgs = context.IsGenericMethod ? context.GetGenericArguments() : null;
                return context.Module.ResolveMethod(token, typeArgs, methodArgs);
            }
            catch (Exception ex) when (ex is ArgumentException or TypeLoadException or FileNotFoundException or FileLoadException
                                           or MissingMethodException or MissingMemberException or BadImageFormatException)
            {
                lock (Unresolved)
                {
                    Unresolved.Add($"{context.DeclaringType?.FullName}::{context.Name}: {ex.GetType().Name} {ex.Message}");
                }
                return null;
            }
        }

        /// <summary>Decodes an IL stream into (opcode, 4-byte token operand or 0).</summary>
        private static IEnumerable<(OpCode Op, int Operand)> Decode(byte[] il)
        {
            int pos = 0;
            while (pos < il.Length)
            {
                OpCode op;
                byte first = il[pos++];
                if (first == 0xFE)
                {
                    if (pos >= il.Length || !TwoByte.TryGetValue(il[pos++], out op))
                    {
                        yield break;
                    }
                }
                else if (!OneByte.TryGetValue(first, out op))
                {
                    yield break;
                }

                int operand = 0;
                switch (op.OperandType)
                {
                    case OperandType.InlineNone:
                        break;
                    case OperandType.ShortInlineBrTarget:
                    case OperandType.ShortInlineI:
                    case OperandType.ShortInlineVar:
                        pos += 1;
                        break;
                    case OperandType.InlineVar:
                        pos += 2;
                        break;
                    case OperandType.InlineI8:
                    case OperandType.InlineR:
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
                yield return (op, operand);
            }
        }
    }

    /// <summary>The built mod assembly (BetterUIX/bin/&lt;configuration&gt;/Mods/betteruix/BetterUIX.dll, same configuration as the tests).</summary>
    internal static string FindModAssembly()
    {
        string configuration = new DirectoryInfo(Path.GetDirectoryName(typeof(MainMenuApiGuardTests).Assembly.Location)!).Name;
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "BetterUIX.sln")))
            {
                string path = Path.Combine(dir.FullName, "BetterUIX", "bin", configuration, "Mods", "betteruix", "BetterUIX.dll");
                Assert.True(File.Exists(path), $"Mod assembly not built: {path}");
                return path;
            }
        }
        throw new InvalidOperationException("BetterUIX.sln not found above " + AppContext.BaseDirectory);
    }

    /// <summary>
    /// Resolves the game's assemblies: anything the test host already has (VintagestoryAPI, so the interface types are the ones the
    /// tests see) comes from the default context; the rest from the game folder (Lib, Mods).
    /// </summary>
    internal sealed class GameLoadContext : AssemblyLoadContext
    {
        private static readonly HashSet<string> TrustedNames = new(
            ((AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string) ?? "")
                .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
                .Select(Path.GetFileNameWithoutExtension)
                .OfType<string>(),
            StringComparer.OrdinalIgnoreCase);

        private readonly string[] _probe;

        public GameLoadContext(string gameDir) : base("BetterUIX.MainMenuApiGuard")
        {
            _probe = new[] { gameDir, Path.Combine(gameDir, "Lib"), Path.Combine(gameDir, "Mods") };
        }

        /// <summary>
        /// The built mod for a test that applies its patches with a real Harmony: a copy of BetterUIX.dll with its own module version id.
        /// Harmony 2.4.2 finds a stored patch's method again by module version id + token, in a <c>Parallel.ForEach</c> over every loaded
        /// assembly whose last match wins (<c>AccessTools.GetMethodByModuleAndToken</c>). Other test classes load BetterUIX.dll into their
        /// own contexts, so with the plain file it got the method of a random copy, bound to another copy of Harmony: a transpiler then fails
        /// with "Value cannot be null. (Parameter 'type')", a prefix runs on another copy's statics. The game loads the mod once.
        /// </summary>
        public Assembly LoadModForPatching() => LoadFromStream(new MemoryStream(WithFreshMvid(File.ReadAllBytes(FindModAssembly()))));

        /// <summary>Changes only the #GUID heap entry of the module row.</summary>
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

        protected override Assembly? Load(AssemblyName name)
        {
            // Shared identities (everything the test host itself has: framework, VintagestoryAPI, cairo-sharp, ...) come from the
            // default context, so signatures of the API members match the ones the tests and Controls see.
            if (name.Name is null || TrustedNames.Contains(name.Name))
            {
                return null;
            }
            foreach (string dir in _probe)
            {
                string path = Path.Combine(dir, name.Name + ".dll");
                if (File.Exists(path))
                {
                    return LoadFromAssemblyPath(path);
                }
            }
            return null;
        }
    }
}

/// <summary>A fact that skips with a clear message when the Vintage Story install (VintagestoryLib.dll) is not present.</summary>
public sealed class GameInstalledFactAttribute : FactAttribute
{
    public GameInstalledFactAttribute()
    {
        if (!File.Exists(MainMenuApiGuardTests.GameLibPath))
        {
            Skip = $"Vintage Story not installed: {MainMenuApiGuardTests.GameLibPath} missing (set VINTAGE_STORY to the game folder).";
        }
    }
}
