using System;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla;

/// <summary>
/// Reflection adapter over BetterMods' settings tabs API (<c>BetterMods.Api.SettingsTabsApi</c>, contract v1; no compile reference): found
/// with <c>Type.GetType("BetterMods.Api.SettingsTabsApi, BetterMods")</c>, else by scanning the loaded assemblies for the full name. Bound once
/// per process (the type, <c>Version</c> == <see cref="UixModSettingsTabs.ApiVersion"/>, every member by name and signature). Missing type
/// = not available (no log: BetterMods absent or older). A wrong version, a missing member or any call that throws logs ONE Warning and
/// switches the adapter off for the session; the settings window then falls back to the "Mod settings" hand-off page. Main thread only.
/// Not a workaround (BetterMods does nothing wrong): a compat bridge behind <see cref="UixVanillaUiConfig.SettingsNativeModTabs"/>.
/// </summary>
internal sealed class BetterModsSettingsApi : IUixModSettingsSource
{
    public const string TypeName = "BetterMods.Api.SettingsTabsApi";
    public const string AssemblyName = "BetterMods";

    /// <summary>BetterMods' mod id (also its Harmony id).</summary>
    public const string ModId = "bettermods";

    private static readonly object Gate = new();
    private static bool resolved;
    private static BetterModsSettingsApi? instance;
    private static volatile bool failed;

    private readonly Func<long> revision;
    private readonly MethodInfo begin;
    private readonly MethodInfo getTabs;
    private readonly MethodInfo getFile;
    private readonly MethodInfo setValue;
    private readonly MethodInfo reset;
    private readonly MethodInfo save;
    private readonly MethodInfo revert;
    private ILogger? logger;

    private BetterModsSettingsApi(Func<long> revision, MethodInfo begin, MethodInfo getTabs, MethodInfo getFile, MethodInfo setValue, MethodInfo reset,
        MethodInfo save, MethodInfo revert)
    {
        this.revision = revision;
        this.begin = begin;
        this.getTabs = getTabs;
        this.getFile = getFile;
        this.setValue = setValue;
        this.reset = reset;
        this.save = save;
        this.revert = revert;
    }

    /// <summary>The bound API, or null (not loaded, wrong version, binding failed or a call failed this session). Never throws.</summary>
    public static BetterModsSettingsApi? Get(ILogger? logger)
    {
        if (failed)
        {
            return null;
        }
        lock (Gate)
        {
            if (!resolved)
            {
                // Not resolved while BetterMods' assembly is not loaded yet: try again on the next call.
                Type? type = FindType();
                if (type is null)
                {
                    return null;
                }
                resolved = true;
                instance = Bind(type, logger);
            }
        }
        if (instance is not null && logger is not null)
        {
            instance.logger = logger;
        }
        return failed ? null : instance;
    }

    /// <summary>Forgets the binding and the failure (a new game session).</summary>
    public static void Reset()
    {
        lock (Gate)
        {
            resolved = false;
            instance = null;
            failed = false;
        }
    }

    private static Type? FindType()
    {
        try
        {
            if (Type.GetType(TypeName + ", " + AssemblyName, throwOnError: false) is { } direct)
            {
                return direct;
            }
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.IsDynamic)
                {
                    continue;
                }
                try
                {
                    if (assembly.GetType(TypeName, throwOnError: false) is { } found)
                    {
                        return found;
                    }
                }
                catch (Exception)
                {
                    // An assembly that cannot list its types is not BetterMods.
                }
            }
        }
        catch (Exception)
        {
            // Treated as not loaded.
        }
        return null;
    }

    private static BetterModsSettingsApi? Bind(Type type, ILogger? logger)
    {
        try
        {
            const BindingFlags Static = BindingFlags.Public | BindingFlags.Static;
            FieldInfo? version = type.GetField("Version", Static);
            object? value = version is { IsLiteral: true } ? version.GetRawConstantValue() : version?.GetValue(null);
            if (value is not int v || v != UixModSettingsTabs.ApiVersion)
            {
                Warn(logger, $"its Version is {value ?? "missing"}, BetterUIX understands {UixModSettingsTabs.ApiVersion}");
                return null;
            }
            MethodInfo? revisionGetter = type.GetProperty("Revision", Static)?.GetGetMethod();
            if (revisionGetter is null || revisionGetter.ReturnType != typeof(long))
            {
                Warn(logger, "Revision (long) is missing");
                return null;
            }
            var revision = (Func<long>)Delegate.CreateDelegate(typeof(Func<long>), revisionGetter);
            MethodInfo begin = Method(type, "BeginSession");
            MethodInfo getTabs = Method(type, "GetTabs");
            MethodInfo getFile = Method(type, "GetFile", typeof(string), typeof(int));
            MethodInfo setValue = Method(type, "SetValue", typeof(string), typeof(int), typeof(string), typeof(object));
            MethodInfo reset = Method(type, "ResetToDefault", typeof(string), typeof(int), typeof(string));
            MethodInfo save = Method(type, "Save", typeof(string), typeof(int), typeof(bool));
            MethodInfo revert = Method(type, "Revert", typeof(string));
            if (setValue.ReturnType != typeof(bool) || reset.ReturnType != typeof(bool))
            {
                Warn(logger, "SetValue / ResetToDefault do not return bool");
                return null;
            }
            return new BetterModsSettingsApi(revision, begin, getTabs, getFile, setValue, reset, save, revert) { logger = logger };
        }
        catch (Exception ex)
        {
            Warn(logger, ex is MissingMethodException ? ex.Message : ex.GetType().Name + ": " + ex.Message);
            return null;
        }
    }

    private static MethodInfo Method(Type type, string name, params Type[] parameters)
        => type.GetMethod(name, BindingFlags.Public | BindingFlags.Static, null, parameters, null)
            ?? throw new MissingMethodException(TypeName + "." + name + "(" + string.Join(", ", Array.ConvertAll(parameters, p => p.Name)) + ") is missing");

    private static void Warn(ILogger? logger, string detail)
    {
        failed = true;
        logger?.Warning("[BetterUIX] BetterMods settings tabs API ({0}) not usable: {1}. BetterMods' settings tabs stay on the \"Mod settings\" page.",
            TypeName, detail);
    }

    /// <summary>Runs a call; any exception switches the adapter off (one Warning) and returns <paramref name="fallback"/>.</summary>
    private T Call<T>(string what, Func<T> call, T fallback)
    {
        if (failed)
        {
            return fallback;
        }
        try
        {
            return call();
        }
        catch (Exception ex)
        {
            Exception inner = ex is TargetInvocationException { InnerException: { } e } ? e : ex;
            Warn(logger, what + " failed: " + inner.GetType().Name + ": " + inner.Message);
            return fallback;
        }
    }

    /// <summary>Whether a call failed this session (the window falls back on its next build).</summary>
    public static bool Failed => failed;

    public long Revision => Call("Revision", revision, -1L);

    public void BeginSession() => Call("BeginSession", () => begin.Invoke(null, null), null);

    public object? GetTabs() => Call("GetTabs", () => getTabs.Invoke(null, null), null);

    public object? GetFile(string modId, int fileIndex) => Call("GetFile", () => getFile.Invoke(null, new object[] { modId, fileIndex }), null);

    public bool SetValue(string modId, int fileIndex, string path, object value)
        => Call("SetValue", () => setValue.Invoke(null, new[] { modId, fileIndex, path, value }) is true, false);

    public bool ResetToDefault(string modId, int fileIndex, string path)
        => Call("ResetToDefault", () => reset.Invoke(null, new object[] { modId, fileIndex, path }) is true, false);

    public object? Save(string modId, int fileIndex, bool allowCommentLoss)
        => Call("Save", () => save.Invoke(null, new object[] { modId, fileIndex, allowCommentLoss }), null);

    public void Revert(string modId) => Call("Revert", () => revert.Invoke(null, new object[] { modId }), null);
}
