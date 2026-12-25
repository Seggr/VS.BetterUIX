using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Fonts;
using Vintagestory.API.Client;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.Client.Gui;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla.MainMenu;

/// <summary>
/// The BetterUIX runtime (<see cref="UixRuntime"/>, the SDF <see cref="SdfShapeRenderer"/>) on the main menu, where no world exists.
/// Main-menu screens reach it through the <see cref="MainMenuUi"/> facade, never directly. Started lazily on the main thread (the first
/// <see cref="Ensure"/>: the sidebar's bar element calls it every menu frame, a screen calls it when it composes) and only while the
/// main-menu gate is open (<see cref="MainMenuHost.IsActive"/>).
/// <para>
/// Why an adapter: vanilla's <c>MainMenuAPI</c> throws on <c>Shader</c>, on <c>Render.CurrentProjectionMatrix</c> /
/// <c>CurrentModelviewMatrix</c> / <c>MvMatrix</c> (not overridden by <c>MainMenuRenderAPI</c>), on <c>World</c> and on <c>Event.RegisterCallback</c> /
/// <c>RegisterGameTickListener</c> / <c>RegisterRenderer</c>; everything else the controls use (2D textures, rectangles, meshes, blend,
/// scissor, Cairo textures, text, icons, <c>PlaySound(string)</c>, input, the <c>ReloadShader</c> event, <c>EnqueueMainThreadTask</c>)
/// works there, except <c>Input.MouseButton</c> (throws; controls read it through <c>UixSafeApi</c>) and tinted textures (drawn black by
/// vanilla's menu quad): both are repaired by <see cref="MainMenuApiFixes"/>. So the runtime gets a <see cref="DispatchProxy"/> <see cref="ICoreClientAPI"/> that forwards every member to the menu
/// API except <c>Shader</c> (<see cref="MenuShaderApi"/>: vanilla's static <c>ShaderRegistry</c>, loaded before the menu, with BetterUIX's
/// shader code read from the mod folder because mod assets are not in the asset manager before the first world) and <c>Render</c>
/// (another proxy: the menu's ortho projection <c>pMatrix</c> and a modelview that shifts GUI z the way
/// <c>MainMenuRenderAPI.Render2DTexture</c> does, <c>z - 20000 + 151</c>, so z 50 lies inside the menu's 0..20001 depth range).
/// </para>
/// <para>
/// Lifecycle: <see cref="SessionStarting"/> (BetterUIX's <c>StartClientSide</c>, before the in-game runtime starts) disposes the menu
/// runtime and suspends it while the world runs; <see cref="SessionEnded"/> (the mod system's <c>Dispose</c>) lets the next menu frame
/// start a fresh one. <see cref="Reset"/> (main-menu patches removed: BetterMods' earlyUnload, BetterMods off) disposes it and the
/// menu's fonts. Any failure (start, shader compile at start) logs ONCE, marks the runtime failed for the process and the menu stays on
/// its Cairo / vanilla controls; a shader disposed later by vanilla's <c>ShaderRegistry.ReloadShaders</c> (graphics settings on the menu)
/// is recompiled at once and then at most every <see cref="RetryMs"/> ms, drawing flat shapes meanwhile.
/// </para>
/// <para>
/// Theme fonts: the bundled TTFs are registered for the process from the folder of BetterUIX.dll the first time the theme is needed
/// (<see cref="FontRegistrar.RegisterFontsFrom"/>). A typography family Cairo still does not resolve is replaced in the menu theme by the
/// game's font (<c>GuiStyle.StandardFontName</c> / <c>DecorativeFontName</c>): <see cref="Theme"/> is that effective theme.
/// </para>
/// </summary>
internal static class MainMenuUixRuntime
{
    /// <summary>Minimum delay between two shader recompiles after the first one (ms).</summary>
    public const long RetryMs = 5000;

    private const string AssetDomain = "betteruix";

    private static readonly Dictionary<string, bool> FamilyResolves = new(StringComparer.Ordinal);
    private static UixRuntime? owned;
    private static FontRegistrar? fonts;
    private static bool fontsTried;
    private static UixTheme? themeSource;
    private static UixTheme? effectiveTheme;
    private static long lastRetry = long.MinValue;
    private static bool failed;
    private static bool foreignLogged;
    private static bool suspended;
    private static int version;

    /// <summary>True once a start failed (logged once); the menu keeps its Cairo / vanilla controls until the patches are re-applied.</summary>
    public static bool Failed => failed;

    /// <summary>True while a world session runs (the in-game runtime owns <see cref="UixRuntime.Current"/>).</summary>
    public static bool Suspended => suspended;

    /// <summary>True while the menu runtime is the running <see cref="UixRuntime.Current"/>.</summary>
    public static bool IsRunning => owned is not null && ReferenceEquals(UixRuntime.Current, owned);

    /// <summary>Bumped whenever the effective menu theme or the runtime's availability changed (see <see cref="MainMenuUi.Version"/>).</summary>
    public static int Version => version;

    /// <summary>The theme for main-menu UI: <see cref="MainMenuHost.Theme"/> with unresolvable font families replaced by the game's.</summary>
    public static UixTheme Theme
    {
        get
        {
            // Fonts first: the theme host checks that Cairo resolves the UI font weight's families when it computes its theme.
            EnsureFonts();
            UixTheme source = MainMenuHost.Theme;
            if (effectiveTheme is not null && ReferenceEquals(source, themeSource))
            {
                return effectiveTheme;
            }
            themeSource = source;
            effectiveTheme = WithResolvableFonts(source);
            version++;
            return effectiveTheme;
        }
    }

    /// <summary>
    /// The runtime to draw with on the main menu (starting the menu one when needed), or null: gate closed, a world session runs,
    /// <paramref name="api"/> is not the menu's API, the start failed, or another runtime is still current. Never throws.
    /// </summary>
    public static UixRuntime? Ensure(ICoreClientAPI? api)
    {
        if (suspended || !MainMenuHost.IsActive || api is not MainMenuAPI menu)
        {
            return null;
        }
        // Menu API repairs (mouse-button source, tinted-texture quad) also when the runtime failed: Cairo fallbacks draw tinted too.
        MainMenuApiFixes.Ensure(menu);
        if (failed)
        {
            return null;
        }
        try
        {
            UixTheme theme = Theme;
            if (!IsRunning)
            {
                if (owned is not null)
                {
                    // Disposed by someone else (a world's UixRuntime.Start without SessionStarting): start again.
                    owned = null;
                    version++;
                }
                if (UixRuntime.Current is not null)
                {
                    // The in-game runtime is still current (its session is not disposed yet): stay Cairo until it is gone.
                    if (!foreignLogged)
                    {
                        foreignLogged = true;
                        MainMenuHost.Logger.Notification("[BetterUIX] Main menu UixRuntime waits: another BetterUIX runtime is still running.");
                    }
                    return null;
                }
                UixRuntime started = UixRuntime.Start(MenuApiProxy.Create(menu), theme, AssetDomain);
                if (!started.Shapes.IsReady)
                {
                    started.Dispose();
                    throw new InvalidOperationException("the SDF shape shader did not compile on the main menu");
                }
                owned = started;
                lastRetry = long.MinValue;
                version++;
                MainMenuHost.Logger.Notification("[BetterUIX] Main menu UixRuntime started (theme '{0}', font '{1}').",
                    theme.Name, theme.Typography.FontFamily);
            }
            UixRuntime runtime = owned!;
            if (!ReferenceEquals(runtime.Theme, theme))
            {
                runtime.SetTheme(theme);
            }
            long now = Environment.TickCount64;
            if (!runtime.Shapes.IsReady && (lastRetry == long.MinValue || now - lastRetry >= RetryMs))
            {
                // ShaderRegistry.ReloadShaders (graphics settings on the menu) disposes every registered program and fires no event here.
                lastRetry = now;
                bool ok = runtime.Shapes.LoadShader() && runtime.Shapes.IsReady;
                MainMenuHost.Logger.Notification("[BetterUIX] Main menu UixRuntime: SDF shader recompiled, ready: {0}.", ok);
            }
            return runtime;
        }
        catch (Exception ex)
        {
            Fail(ex);
            return null;
        }
    }

    /// <summary>Re-applies the effective theme to the running menu runtime at once (after a preset switch on the menu).</summary>
    public static void SyncTheme()
    {
        try
        {
            UixTheme theme = Theme;
            if (IsRunning && !ReferenceEquals(owned!.Theme, theme))
            {
                owned.SetTheme(theme);
            }
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    /// <summary>A world session starts (before the in-game runtime): dispose the menu runtime and keep it off until the session ends.</summary>
    public static void SessionStarting()
    {
        suspended = true;
        DisposeOwned();
        version++;
    }

    /// <summary>The world session ended (its runtime and theme host are disposed): the next menu frame may start the menu runtime.</summary>
    public static void SessionEnded()
    {
        suspended = false;
        foreignLogged = false;
        themeSource = null;
        effectiveTheme = null;
        version++;
    }

    /// <summary>The main-menu patches were removed: dispose the runtime and the menu's fonts, forget the failure.</summary>
    public static void Reset()
    {
        DisposeOwned();
        MainMenuApiFixes.Reset();
        MainMenuScreenGuard.Reset();
        failed = false;
        foreignLogged = false;
        themeSource = null;
        effectiveTheme = null;
        try
        {
            fonts?.Dispose();
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] Could not unregister the main menu fonts: {0}", ex.Message);
        }
        fonts = null;
        fontsTried = false;
        FamilyResolves.Clear();
        version++;
    }

    private static void DisposeOwned()
    {
        UixRuntime? runtime = owned;
        owned = null;
        if (runtime is not null && ReferenceEquals(UixRuntime.Current, runtime))
        {
            try
            {
                runtime.Dispose();
            }
            catch (Exception ex)
            {
                MainMenuHost.Logger.Warning("[BetterUIX] Could not dispose the main menu UixRuntime: {0}", ex.Message);
            }
        }
    }

    private static void Fail(Exception ex)
    {
        bool first = !failed;
        failed = true;
        DisposeOwned();
        version++;
        if (first)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] Main menu UixRuntime unavailable; the main menu keeps its Cairo / vanilla controls: {0}", ex);
        }
    }

    /// <summary>
    /// Registers the bundled fonts once per activation (from the folder of BetterUIX.dll). Never throws. Also called by
    /// <see cref="MainMenuHost"/> before it loads the menu's theme host (its UI font weight check needs the fonts).
    /// </summary>
    internal static void EnsureFonts()
    {
        if (fontsTried)
        {
            return;
        }
        fontsTried = true;
        FamilyResolves.Clear();
        try
        {
            string location = typeof(MainMenuUixRuntime).Assembly.Location;
            string? dir = string.IsNullOrEmpty(location) ? null : Path.GetDirectoryName(location);
            if (dir is null)
            {
                MainMenuHost.Logger.Notification("[BetterUIX] Main menu: BetterUIX.dll location unknown; theme fonts fall back to the game font.");
                return;
            }
            fonts = new FontRegistrar(MainMenuHost.Logger);
            fonts.RegisterFontsFrom(dir, AssetDomain);
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] Main menu font registration failed; theme fonts fall back to the game font: {0}", ex.Message);
        }
    }

    /// <summary>The theme with every typography family Cairo cannot resolve replaced by the game's font (same instance when all resolve).</summary>
    private static UixTheme WithResolvableFonts(UixTheme theme)
    {
        UixTypography t = UixLanguageFonts.WithKnownFonts(theme.Typography, GuiStyle.StandardFontName, GuiStyle.DecorativeFontName, Resolves);
        if (ReferenceEquals(t, theme.Typography))
        {
            return theme;
        }
        MainMenuHost.Logger.Notification("[BetterUIX] Main menu theme fonts: '{0}' / '{1}' / '{2}' (game font where a theme font is not available).",
            t.FontFamily, t.MediumFontFamily, t.DecorativeFontFamily);
        return theme with { Typography = t };
    }

    private static bool Resolves(string family)
    {
        if (string.IsNullOrWhiteSpace(family))
        {
            return false;
        }
        if (!FamilyResolves.TryGetValue(family, out bool ok))
        {
            try
            {
                ok = FontRegistrar.CairoResolvesFamily(family);
            }
            catch (Exception)
            {
                ok = false;
            }
            FamilyResolves[family] = ok;
        }
        return ok;
    }

    /// <summary>The menu's <see cref="ICoreClientAPI"/> with <c>Shader</c> and <c>Render</c> replaced; every other member forwards.</summary>
    internal class MenuApiProxy : DispatchProxy
    {
        private MainMenuAPI target = null!;
        private IRenderAPI render = null!;
        private IShaderAPI shader = null!;

        public static ICoreClientAPI Create(MainMenuAPI menu)
        {
            ICoreClientAPI api = DispatchProxy.Create<ICoreClientAPI, MenuApiProxy>();
            var proxy = (MenuApiProxy)(object)api;
            proxy.target = menu;
            proxy.render = MenuRenderProxy.Create((MainMenuRenderAPI)menu.Render);
            proxy.shader = new MenuShaderApi();
            return api;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            switch (targetMethod?.Name)
            {
                case "get_Render":
                    return render;
                case "get_Shader":
                    return shader;
            }
            return Forward(targetMethod!, target, args);
        }
    }

    /// <summary>The menu's render API with the three matrix getters vanilla leaves unimplemented on the menu.</summary>
    internal class MenuRenderProxy : DispatchProxy
    {
        // Same z shift as MainMenuRenderAPI.Render2DTexture (z - 20000 + 151), so GUI z 50 maps into the 0..20001 ortho range.
        private static readonly float[] ModelView = Mat4f.Translate(Mat4f.Create(), Mat4f.Create(), 0f, 0f, -20000f + 151f);
        // The same matrix as the double-precision stack SdfShapeRenderer reads.
        private static readonly StackMatrix4 ModelViewStack = CreateModelViewStack();
        private MainMenuRenderAPI target = null!;

        public static IRenderAPI Create(MainMenuRenderAPI menuRender)
        {
            IRenderAPI api = DispatchProxy.Create<IRenderAPI, MenuRenderProxy>();
            ((MenuRenderProxy)(object)api).target = menuRender;
            return api;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            switch (targetMethod?.Name)
            {
                case "get_CurrentProjectionMatrix":
                    return target.pMatrix;
                case "get_CurrentModelviewMatrix":
                    return ModelView;
                case "get_MvMatrix":
                    return ModelViewStack;
            }
            return Forward(targetMethod!, target, args);
        }

        private static StackMatrix4 CreateModelViewStack()
        {
            // Size 2 for one matrix: StackMatrix4 throws when a push fills its last entry.
            var stack = new StackMatrix4(2);
            stack.Push(Array.ConvertAll(ModelView, v => (double)v));
            return stack;
        }
    }

    /// <summary>
    /// Vanilla's (internal) in-game <c>ShaderAPI</c> without the game: <c>ShaderRegistry</c> is static and loaded before the menu.
    /// <see cref="RegisterFileShaderProgram"/> reads BetterUIX's shader files from the mod folder (assets are not loaded before the first
    /// world) and registers them as a memory program; other domains load through the asset manager like vanilla.
    /// </summary>
    internal sealed class MenuShaderApi : IShaderAPI
    {
        public IShaderProgram NewShaderProgram() => new ShaderProgram();

        public IShader NewShader(EnumShaderType shaderType) => new Shader { Type = shaderType };

        public IShaderProgram GetProgram(int renderPass) => ShaderRegistry.getProgram(renderPass);

        public IShaderProgram GetProgramByName(string name) => ShaderRegistry.getProgramByName(name);

        public bool IsGLSLVersionSupported(string minVersion) => ShaderRegistry.IsGLSLVersionSupported(minVersion);

        public int RegisterFileShaderProgram(string name, IShaderProgram program)
        {
            var prog = (ShaderProgram)program;
            if (prog.AssetDomain == AssetDomain && ReadModShader(name, ".vsh") is { } vsh && ReadModShader(name, ".fsh") is { } fsh
                && prog.VertexShader is not null && prog.FragmentShader is not null)
            {
                prog.VertexShader.Code = vsh;
                prog.FragmentShader.Code = fsh;
                prog.LoadFromFile = false;
            }
            else
            {
                prog.LoadFromFile = true;
            }
            return ShaderRegistry.RegisterShaderProgram(name, prog);
        }

        public int RegisterMemoryShaderProgram(string name, IShaderProgram program)
        {
            ((ShaderProgram)program).LoadFromFile = false;
            return ShaderRegistry.RegisterShaderProgram(name, (ShaderProgram)program);
        }

        public bool ReloadShaders() => ShaderRegistry.ReloadShaders();

        private static string? ReadModShader(string name, string extension)
        {
            string location = typeof(MainMenuUixRuntime).Assembly.Location;
            string? dir = string.IsNullOrEmpty(location) ? null : Path.GetDirectoryName(location);
            string? path = dir is null ? null : Path.Combine(dir, "assets", AssetDomain, "shaders", name + extension);
            return path is not null && File.Exists(path) ? File.ReadAllText(path) : null;
        }
    }

    private static object? Forward(MethodInfo method, object target, object?[]? args)
    {
        try
        {
            return method.Invoke(target, args);
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            throw;
        }
    }
}
