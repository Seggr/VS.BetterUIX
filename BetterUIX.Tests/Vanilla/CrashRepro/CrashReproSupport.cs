using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Cairo;
using Path = System.IO.Path;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Vanilla.CrashRepro;

/// <summary>
/// Shared infrastructure of the crash-to-desktop reproduction tests (player report: BetterUIX 1.0.1 / 1.0.2 on game 1.22.x,
/// no log, when a firepit recomposes, a quern opens or the tool mode menu of a Prospecting Pick opens).
/// <list type="bullet">
/// <item>Loads the SHIPPED mod assembly (<c>BetterUIX/bin/&lt;config&gt;/Mods/betteruix/BetterUIX.dll</c>, which carries its own
/// copy of the Controls sources) into a <see cref="MainMenuApiGuardTests.GameLoadContext"/>, so the real patch / compose code runs
/// (VintagestoryLib, VSSurvivalMod, VSEssentials and 0Harmony come from the game folder).</item>
/// <item>Loads the game's native <c>libcairo-2.dll</c> so real Cairo surfaces work in the test host (cairo-sharp's own resolver
/// only handles Linux / macOS; once the module is loaded by full path, its <c>DllImport("libcairo-2")</c> binds to it).</item>
/// </list>
/// A no-log CTD means a native fault (heap corruption, access violation) or a StackOverflow, so a crash of the test host itself counts
/// as a reproduction: every suspect runs in its own test class (run them one class at a time with <c>test.ps1 -Target</c>).
/// </summary>
internal static class CrashReproHost
{
    private static readonly object Gate = new();
    private static MainMenuApiGuardTests.GameLoadContext? context;
    private static Assembly? mod;
    private static bool cairoLoaded;

    /// <summary>The shipped BetterUIX mod assembly (loaded once per test host).</summary>
    public static Assembly Mod
    {
        get
        {
            lock (Gate)
            {
                if (mod is null)
                {
                    context = new MainMenuApiGuardTests.GameLoadContext(MainMenuApiGuardTests.GameDir);
                    mod = context.LoadFromAssemblyPath(MainMenuApiGuardTests.FindModAssembly());
                }
                return mod;
            }
        }
    }

    /// <summary>A game assembly (VintagestoryLib, VSSurvivalMod, ...) from the same load context as the mod.</summary>
    public static Assembly Game(string name)
    {
        _ = Mod;
        lock (Gate)
        {
            return context!.LoadFromAssemblyName(new AssemblyName(name));
        }
    }

    public static Type ModType(string fullName) => Mod.GetType(fullName, throwOnError: true)!;

    public static Type GameType(string assembly, string fullName) => Game(assembly).GetType(fullName, throwOnError: true)!;

    /// <summary>Loads the game's native libcairo-2.dll into the test host (idempotent).</summary>
    public static void EnsureNativeCairo()
    {
        lock (Gate)
        {
            if (cairoLoaded)
            {
                return;
            }
            string path = Path.Combine(MainMenuApiGuardTests.GameDir, "Lib", "libcairo-2.dll");
            Assert.True(File.Exists(path), "Native cairo not found: " + path);
            NativeLibrary.Load(path);
            cairoLoaded = true;
            // Smoke test: a real surface round trip (throws DllNotFoundException if the binding did not take).
            using var surface = new ImageSurface(Format.Argb32, 4, 4);
            using var ctx = new Context(surface);
            ctx.SetSourceRGBA(1, 0, 0, 1);
            ctx.Paint();
        }
    }

    public static object? Static(Type type, string member, params object?[] args)
    {
        const BindingFlags all = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        MethodInfo? method = type.GetMethods(all).FirstOrDefault(m => m.Name == member && m.GetParameters().Length == args.Length);
        if (method is not null)
        {
            return Invoke(method, null, args);
        }
        PropertyInfo? property = type.GetProperty(member, all);
        if (property is not null)
        {
            return property.GetValue(null);
        }
        FieldInfo field = type.GetField(member, all) ?? throw new MissingMemberException(type.FullName, member);
        return field.GetValue(null);
    }

    public static void SetStaticProperty(Type type, string name, object? value)
        => type.GetProperty(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!
            .SetValue(null, value);

    /// <summary>Invokes, unwrapping <see cref="TargetInvocationException"/> so the real exception reaches the test output.</summary>
    public static object? Invoke(MethodBase method, object? target, object?[] args)
    {
        try
        {
            return method is ConstructorInfo ctor && target is null ? ctor.Invoke(args) : method.Invoke(target, args);
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            throw;
        }
    }

    public static void SetField(object target, string name, object? value)
    {
        for (Type? t = target.GetType(); t is not null; t = t.BaseType)
        {
            FieldInfo? f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (f is not null)
            {
                f.SetValue(target, value);
                return;
            }
        }
        throw new MissingFieldException(target.GetType().FullName, name);
    }

    public static object? GetField(object target, string name)
    {
        for (Type? t = target.GetType(); t is not null; t = t.BaseType)
        {
            FieldInfo? f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (f is not null)
            {
                return f.GetValue(target);
            }
        }
        throw new MissingFieldException(target.GetType().FullName, name);
    }

    /// <summary>Allocates, draws and frees a burst of native (Cairo) and managed memory, then forces full GCs and finalizers: heap
    /// corruption from an earlier out-of-bounds write tends to surface here (as a host crash) instead of silently.</summary>
    public static void ChurnHeaps(int rounds = 40)
    {
        var keep = new List<object>();
        for (int i = 0; i < rounds; i++)
        {
            int w = 37 + (i * 13 % 300), h = 21 + (i * 7 % 200);
            using (var s = new ImageSurface(Format.Argb32, w, h))
            using (var c = new Context(s))
            {
                c.SetSourceRGBA(0.2, 0.4, 0.6, 0.8);
                c.Rectangle(1, 1, w - 2, h - 2);
                c.Fill();
                s.Flush();
            }
            IntPtr block = Marshal.AllocHGlobal(16 + i * 64);
            Marshal.FreeHGlobal(block);
            keep.Add(new int[(i * 977) % 40000 + 1]);
            keep.Add(new string('x', i * 31 % 500));
            if (i % 8 == 0)
            {
                keep.Clear();
                GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
            }
        }
        keep.Clear();
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }
}

/// <summary>
/// An ImageSurface over a native buffer with a sentinel guard zone after the pixels: an out-of-bounds write by anything that
/// treats the surface as w x h ints (cairo-sharp's GaussianBlur) lands in the guard and is detected deterministically instead of
/// corrupting the process heap. The guard is 64 KiB so even a full extra row at any tested width stays inside it.
/// </summary>
internal sealed class GuardedSurface : IDisposable
{
    public const int Sentinel = unchecked((int)0xA5C3E1F7);
    private const int GuardInts = 16 * 1024;
    private readonly IntPtr buffer;

    public GuardedSurface(int width, int height)
    {
        Width = width;
        Height = height;
        int pixels = width * height;
        buffer = Marshal.AllocHGlobal((pixels + GuardInts) * sizeof(int));
        for (int i = 0; i < pixels; i++)
        {
            Marshal.WriteInt32(buffer, i * sizeof(int), 0);
        }
        for (int i = 0; i < GuardInts; i++)
        {
            Marshal.WriteInt32(buffer, (pixels + i) * sizeof(int), Sentinel);
        }
        // Stride = width * 4: exactly what cairo_format_stride_for_width(ARGB32) gives and what GaussianBlur assumes.
        Surface = new ImageSurface(buffer, Format.Argb32, width, height, width * 4);
    }

    public int Width { get; }

    public int Height { get; }

    public ImageSurface Surface { get; }

    /// <summary>Number of guard ints overwritten (0 = every write stayed inside the w x h pixels).</summary>
    public int CorruptedGuardInts()
    {
        Surface.Flush();
        int count = 0;
        int pixels = Width * Height;
        for (int i = 0; i < GuardInts; i++)
        {
            if (Marshal.ReadInt32(buffer, (pixels + i) * sizeof(int)) != Sentinel)
            {
                count++;
            }
        }
        return count;
    }

    public void Dispose()
    {
        Surface.Dispose();
        Marshal.FreeHGlobal(buffer);
    }
}

/// <summary>Records every texture id the fake GUI API hands out / deletes / renders, and the logger's errors and warnings.</summary>
internal sealed class FakeGameLedger
{
    private int nextTextureId = 1000;

    public HashSet<int> LiveTextures { get; } = new();

    public List<string> Findings { get; } = new();

    public List<string> Errors { get; } = new();

    public List<string> Warnings { get; } = new();

    public int Uploads { get; private set; }

    public int NewTextureId(int width, int height)
    {
        Uploads++;
        int id = ++nextTextureId;
        LiveTextures.Add(id);
        return id;
    }

    public void CountUpload() => Uploads++;

    public void Delete(int id)
    {
        if (id != 0 && !LiveTextures.Remove(id))
        {
            Findings.Add($"DeleteTexture({id}) on an id that is not live (double free)");
        }
    }

    public void Rendered(int id, string via)
    {
        if (id != 0 && !LiveTextures.Contains(id))
        {
            Findings.Add($"{via}({id}) renders a deleted texture");
        }
    }
}

/// <summary>
/// A recursive <see cref="DispatchProxy"/> fake of the client API: interface-typed getters return (cached) nested fakes, value types
/// default, strings "". <see cref="FakeGame"/> intercepts the members whose behaviour matters (composer manager, Cairo texture
/// upload / delete / render, logger). Never touches GL: every GL-backed member is a no-op that only updates the ledger.
/// </summary>
public class AutoFake : DispatchProxy
{
    internal FakeGame Game = null!;
    internal Type Interface = null!;
    private readonly ConcurrentDictionary<string, object?> getters = new();

    protected override object? Invoke(MethodInfo? method, object?[]? args)
    {
        if (method is null)
        {
            return null;
        }
        args ??= Array.Empty<object?>();
        if (Game.TryHandle(Interface, method, args, out object? handled))
        {
            return handled;
        }
        Type type = method.ReturnType;
        if (type == typeof(void) || type.IsByRef)
        {
            return null;
        }
        bool getter = method.Name.StartsWith("get_", StringComparison.Ordinal) && args.Length == 0;
        if (getter && getters.TryGetValue(method.Name, out object? cached))
        {
            return cached;
        }
        object? value = type.IsValueType ? Activator.CreateInstance(type)
            : type == typeof(string) ? ""
            : type.IsInterface && !type.ContainsGenericParameters ? Game.Create(type)
            : type.IsArray ? Array.CreateInstance(type.GetElementType()!, 0)
            // Empty framework collections (e.g. IPlayerInventoryManager.Inventories) instead of null.
            : type.IsClass && !type.IsAbstract && type.Namespace?.StartsWith("System.Collections", StringComparison.Ordinal) == true
                && type.GetConstructor(Type.EmptyTypes) is not null ? Activator.CreateInstance(type)
            : null;
        if (getter)
        {
            getters[method.Name] = value;
        }
        return value;
    }
}

/// <summary>The fake client: one <see cref="ICoreClientAPI"/> graph, a real VintagestoryLib <c>GuiComposerManager</c>, a ledger.</summary>
internal sealed class FakeGame
{
    private readonly object? composerManager;
    private readonly MethodInfo? createCompo;
    private IconUtil? icons;

    public FakeGame(bool realComposerManager)
    {
        Api = Create<ICoreClientAPI>();
        Logger = Create<ILogger>();
        if (realComposerManager)
        {
            Type managerType = CrashReproHost.GameType("VintagestoryLib", "Vintagestory.Client.NoObf.GuiComposerManager");
            composerManager = Activator.CreateInstance(managerType, Api);
            createCompo = managerType.GetMethod("Create", new[] { typeof(string), typeof(ElementBounds) });
        }
    }

    public ICoreClientAPI Api { get; }

    public ILogger Logger { get; }

    public FakeGameLedger Ledger { get; } = new();

    /// <summary>The composer the real GuiComposerManager holds under <paramref name="key"/> (CreateCompo with that key disposes it).</summary>
    public GuiComposer? ManagerComposer(string key)
    {
        var map = (System.Collections.IDictionary)composerManager!.GetType()
            .GetField("dialogComposers", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.GetValue(composerManager)!;
        return map.Contains(key) ? (GuiComposer?)map[key] : null;
    }

    /// <summary>Stand-in for the game window (ElementWindowBounds needs the real platform): 1920 x 1080 at the origin.</summary>
    public ElementBounds Window { get; } = MakeWindow();

    private static ElementBounds MakeWindow()
    {
        ElementBounds window = ElementBounds.Fixed(0, 0, 1920, 1080);
        window.ParentBounds = ElementBounds.Empty;
        return window;
    }

    public T Create<T>() where T : class => (T)Create(typeof(T))!;

    /// <summary>A fake of <paramref name="type"/>, or null when DispatchProxy cannot implement it (interfaces with internal
    /// members, e.g. IClientPlayer): callers then see null exactly like an absent player / service.</summary>
    public object? Create(Type type)
    {
        object proxy;
        try
        {
            proxy = DispatchProxy.Create(type, typeof(AutoFake));
        }
        catch (TypeLoadException)
        {
            return null;
        }
        var fake = (AutoFake)proxy;
        fake.Game = this;
        fake.Interface = type;
        return proxy;
    }

    internal bool TryHandle(Type iface, MethodInfo method, object?[] args, out object? result)
    {
        result = null;
        string name = method.Name;
        if (iface == typeof(ICoreClientAPI))
        {
            switch (name)
            {
                case "get_Logger":
                    result = Logger;
                    return true;
                case "get_Side":
                    result = EnumAppSide.Client;
                    return true;
                case "get_IsShuttingDown":
                    result = false;
                    return true;
            }
            return false;
        }
        if (iface == typeof(ILogger))
        {
            if (name is "Error" or "Fatal" or "Warning" or "Log" or "LogException")
            {
                string text = Format(args);
                bool error = name is "Error" or "Fatal" or "LogException"
                    || (name == "Log" && args.Length > 0 && args[0] is EnumLogType t && t is EnumLogType.Error or EnumLogType.Fatal);
                bool warning = name == "Warning" || (name == "Log" && args.Length > 0 && args[0] is EnumLogType.Warning);
                if (error)
                {
                    Ledger.Errors.Add(text);
                }
                else if (warning)
                {
                    Ledger.Warnings.Add(text);
                }
            }
            return method.ReturnType == typeof(void);
        }
        if (iface == typeof(ITranslationService))
        {
            // Lang without the asset tables: every key translates to itself (what Lang.Get does for an unknown key).
            if (method.ReturnType == typeof(string))
            {
                result = args.Length > 0 && args[0] is string key ? key : "";
                return true;
            }
            return false;
        }
        if (iface == typeof(IGuiAPI))
        {
            switch (name)
            {
                case "CreateCompo" when composerManager is not null:
                {
                    var bounds = (ElementBounds)args[1]!;
                    // CreateCompo would parent to an ElementWindowBounds (needs ScreenManager.Platform): parent to the fake window.
                    bounds.ParentBounds ??= Window;
                    result = CrashReproHost.Invoke(createCompo!, composerManager, new[] { args[0], bounds });
                    return true;
                }
                case "LoadOrUpdateCairoTexture":
                {
                    var surface = (ImageSurface)args[0]!;
                    var texture = (LoadedTexture?)args[2] ?? new LoadedTexture(Api);
                    ReadPixels(surface); // what the GL upload does: read the whole w x h surface
                    if (texture.TextureId == 0 || texture.Width != surface.Width || texture.Height != surface.Height)
                    {
                        if (texture.TextureId != 0)
                        {
                            Ledger.Delete(texture.TextureId);
                        }
                        texture.TextureId = Ledger.NewTextureId(surface.Width, surface.Height);
                    }
                    else
                    {
                        Ledger.CountUpload();
                    }
                    texture.Width = surface.Width;
                    texture.Height = surface.Height;
                    args[2] = texture;
                    return true;
                }
                case "LoadCairoTexture":
                    ReadPixels((ImageSurface)args[0]!);
                    result = Ledger.NewTextureId(((ImageSurface)args[0]!).Width, ((ImageSurface)args[0]!).Height);
                    return true;
                case "DeleteTexture":
                    Ledger.Delete((int)args[0]!);
                    return true;
                case "get_Icons":
                    result = icons ??= new IconUtil(Api);
                    return true;
            }
            return false;
        }
        if (iface == typeof(IRenderAPI))
        {
            if (name.StartsWith("Render2DTexture", StringComparison.Ordinal) || name == "RenderTexture")
            {
                if (args.Length > 0 && args[0] is int id)
                {
                    Ledger.Rendered(id, name);
                }
                return method.ReturnType == typeof(void);
            }
            if (name == "Render2DLoadedTexture" && args.Length > 0 && args[0] is LoadedTexture loaded)
            {
                Ledger.Rendered(loaded.TextureId, name);
                return true;
            }
            return false;
        }
        return false;
    }

    private static void ReadPixels(ImageSurface surface)
    {
        surface.Flush();
        int bytes = surface.Stride * surface.Height;
        if (bytes <= 0)
        {
            return;
        }
        var copy = new byte[bytes];
        Marshal.Copy(surface.DataPtr, copy, 0, bytes);
    }

    private static string Format(object?[] args)
    {
        try
        {
            int start = args.Length > 0 && args[0] is EnumLogType ? 1 : 0;
            if (args.Length > start && args[start] is string format)
            {
                object?[] rest = args.Length > start + 1 && args[start + 1] is object?[] arr ? arr : Array.Empty<object?>();
                return rest.Length == 0 ? format : string.Format(format, rest);
            }
            return string.Join(" | ", args.Skip(start).Select(a => a?.ToString()));
        }
        catch (FormatException)
        {
            return string.Join(" | ", args.Select(a => a?.ToString()));
        }
    }
}

/// <summary>
/// Installs the SHIPPED mod's process-wide singletons for one test (its own copy of <c>UixRuntime.Current</c> with the default
/// dark theme, <c>VanillaUiHost.Current</c> with a default <c>UixVanillaUiConfig</c> = every replacement and restyle on) and resets
/// EVERY BetterUIX static the scenarios touch before and after (LegacyRestyle failed-patch set, the dialog patch kits' per-dialog
/// states, the runtimes) so no state leaks between tests. Also saves / restores <see cref="RuntimeEnv.GUIScale"/>.
/// </summary>
internal sealed class ModSession : IDisposable
{
    private readonly float savedScale;

    private readonly string? savedLocale;
    private readonly bool installedLang;

    public ModSession(FakeGame game, float guiScale)
    {
        savedScale = RuntimeEnv.GUIScale;
        // Vanilla elements call Lang.Get (e.g. GuiElementDialogTitleBar's Fixed / Movable menu): without loaded tables that
        // throws, so a self-translating fake "en" service is installed for the session and removed afterwards.
        savedLocale = Lang.CurrentLocale;
        if (!Lang.AvailableLanguages.ContainsKey("en"))
        {
            Lang.AvailableLanguages["en"] = game.Create<ITranslationService>();
            installedLang = true;
        }
        SetLocale("en");
        ResetModStatics();
        Game = game;
        RuntimeEnv.GUIScale = guiScale;

        object theme = CrashReproHost.Static(CrashReproHost.ModType("BetterUIX.Controls.Theme.UixDefaultTheme"), "Dark")!;
        Type runtimeType = CrashReproHost.ModType("BetterUIX.Controls.Core.UixRuntime");
        Runtime = CrashReproHost.Static(runtimeType, "Start", game.Api, theme, "betteruix")!;

        Type hostType = CrashReproHost.ModType("BetterUIX.Vanilla.VanillaUiHost");
        Type configType = CrashReproHost.ModType("BetterUIX.Controls.Vanilla.UixVanillaUiConfig");
        object config = Activator.CreateInstance(configType)!;
        ConstructorInfo ctor = hostType.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            .Single(c => c.GetParameters().Length == 3);
        Host = CrashReproHost.Invoke(ctor, null, new[] { game.Api, game.Logger, config })!;
        CrashReproHost.SetStaticProperty(hostType, "Current", Host);
        // Expected in the fake (no GL): the SDF shader "fails to compile" and the runtime draws flat fallbacks. Not a finding.
        game.Ledger.Errors.Clear();
        game.Ledger.Warnings.Clear();
    }

    public FakeGame Game { get; }

    public object Runtime { get; }

    public object Host { get; }

    /// <summary>Resets every BetterUIX static / singleton the crash scenarios touch (mod assembly copy).</summary>
    public static void ResetModStatics()
    {
        CrashReproHost.Static(CrashReproHost.ModType("BetterUIX.Vanilla.LegacyRestyle"), "Reset");
        CrashReproHost.Static(CrashReproHost.ModType("BetterUIX.Vanilla.MachineDialogPatch"), "Reset");
        CrashReproHost.Static(CrashReproHost.ModType("BetterUIX.Vanilla.SelectorDialogPatch"), "Reset");
        Type runtimeType = CrashReproHost.ModType("BetterUIX.Controls.Core.UixRuntime");
        (CrashReproHost.Static(runtimeType, "Current") as IDisposable)?.Dispose();
        CrashReproHost.SetStaticProperty(runtimeType, "Current", null);
        CrashReproHost.SetStaticProperty(CrashReproHost.ModType("BetterUIX.Vanilla.VanillaUiHost"), "Current", null);
    }

    private static void SetLocale(string? locale)
        => typeof(Lang).GetProperty(nameof(Lang.CurrentLocale), BindingFlags.Static | BindingFlags.Public)!.SetValue(null, locale);

    public void Dispose()
    {
        try
        {
            ResetModStatics();
        }
        finally
        {
            RuntimeEnv.GUIScale = savedScale;
            if (installedLang)
            {
                Lang.AvailableLanguages.Remove("en");
            }
            SetLocale(savedLocale);
        }
    }
}

/// <summary>A theory that skips with a clear message when the Vintage Story install (VintagestoryLib.dll) is not present.</summary>
public sealed class GameInstalledTheoryAttribute : TheoryAttribute
{
    public GameInstalledTheoryAttribute()
    {
        if (!File.Exists(MainMenuApiGuardTests.GameLibPath))
        {
            Skip = $"Vintage Story not installed: {MainMenuApiGuardTests.GameLibPath} missing (set VINTAGE_STORY to the game folder).";
        }
    }
}

/// <summary>
/// A theory that can kill the test host by design (a native heap / managed heap corruption reproduction). Skipped unless the
/// game is installed AND the environment variable <c>BETTERUIX_CRASH_REPRO=1</c> is set, so a normal full <c>test.ps1</c> run is
/// never aborted. Run one class at a time: <c>$env:BETTERUIX_CRASH_REPRO = '1'; .\test.ps1 -Target &lt;class&gt;</c>.
/// </summary>
public sealed class HostCrashReproTheoryAttribute : TheoryAttribute
{
    public const string Variable = "BETTERUIX_CRASH_REPRO";

    public HostCrashReproTheoryAttribute()
    {
        if (!File.Exists(MainMenuApiGuardTests.GameLibPath))
        {
            Skip = $"Vintage Story not installed: {MainMenuApiGuardTests.GameLibPath} missing (set VINTAGE_STORY to the game folder).";
        }
        else if (Environment.GetEnvironmentVariable(Variable) != "1")
        {
            Skip = $"Host-crash reproduction (may abort the test run): set {Variable}=1 and run this class alone with test.ps1 -Target.";
        }
    }
}
