using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using Vintagestory.GameContent;
using ILogger = Vintagestory.API.Common.ILogger;
using ItemStack = Vintagestory.API.Common.ItemStack;

namespace BetterUIX.Vanilla.EvenBetterHandbook;

/// <summary>
/// Reflection adapter over EvenBetterHandbook's public API (<c>EvenBetterHandbook.Api.HandbookApi</c>, contract v1; no compile
/// reference), same pattern as <see cref="BetterModsSettingsApi"/>: found with <c>Type.GetType("EvenBetterHandbook.Api.HandbookApi,
/// EvenBetterHandbook")</c>, else by scanning the loaded assemblies for the full name. <c>Version</c> must equal
/// <see cref="UixEvenBetterHandbook.ApiVersion"/>; then every member the skin uses is bound ONCE to a typed delegate
/// (<see cref="Delegate.CreateDelegate(Type, MethodInfo)"/>: a missing member or a changed signature fails the bind). Missing type = not
/// available (no log). A wrong version or a missing required member logs ONE Warning per session and the skin stays off (EvenBetterHandbook's
/// own window is used). The bookmark members (<c>IsBookmarked</c>, <c>SetBookmarked</c>) are optional: without them
/// <see cref="HasBookmarks"/> is false and the window shows no bookmark toggle. <c>ResetRowTextures</c> is optional too (without it a
/// theme change leaves the row textures stale until EvenBetterHandbook rebuilds them). Every signature uses BCL and Vintage Story types only.
/// Main thread only (EvenBetterHandbook's rule). Not a workaround: a compat bridge behind
/// <see cref="UixVanillaUiConfig.SkinEvenBetterHandbook"/>.
/// </summary>
internal sealed class EvenBetterHandbookApi
{
    private EvenBetterHandbookApi()
    {
    }

    /// <summary><c>HandbookApi.IsActive</c>: EvenBetterHandbook replaces the vanilla handbook this game session.</summary>
    public Func<bool> IsActive { get; private init; } = null!;

    /// <summary><c>HandbookApi.IsReady</c>: the world's handbook exists (possibly still building).</summary>
    public Func<bool> IsReady { get; private init; } = null!;

    /// <summary><c>HandbookApi.Revision</c>: increments when pages, index, status or presenter changed.</summary>
    public Func<long> Revision { get; private init; } = null!;

    /// <summary>Subscribes to <c>HandbookApi.Changed</c> (a static event: always remove it again, see <see cref="RemoveChanged"/>).</summary>
    public Action<Action> AddChanged { get; private init; } = null!;

    /// <summary>Unsubscribes from <c>HandbookApi.Changed</c>.</summary>
    public Action<Action> RemoveChanged { get; private init; } = null!;

    /// <summary><c>HandbookApi.GetStatus()</c>: (Phase, Done, Total, localized Line).</summary>
    public Func<(string Phase, int Done, int Total, string Line)> GetStatus { get; private init; } = null!;

    /// <summary><c>HandbookApi.GetTabs()</c>: the category tabs in display order.</summary>
    public Func<IReadOnlyList<(string? Code, string Label, float GapBefore)>> GetTabs { get; private init; } = null!;

    /// <summary><c>HandbookApi.Search(query, tabCode, max)</c>: vanilla's matching and order; max &lt;= 0 = all.</summary>
    public Func<string?, string?, int, (IReadOnlyList<GuiHandbookPage> Pages, int Total)> Search { get; private init; } = null!;

    /// <summary><c>HandbookApi.HasPage(code)</c>.</summary>
    public Func<string, bool> HasPage { get; private init; } = null!;

    /// <summary><c>HandbookApi.TryGetPage(code)</c>: the page ready to compose, or null.</summary>
    public Func<string, GuiHandbookPage?> TryGetPage { get; private init; } = null!;

    /// <summary><c>HandbookApi.GetAllStacks()</c>: the <c>allstacks</c> argument of <c>GuiHandbookPage.ComposePage</c>.</summary>
    public Func<ItemStack[]> GetAllStacks { get; private init; } = null!;

    /// <summary><c>HandbookApi.PresenterOwner</c>: the active presenter's mod id, or null.</summary>
    public Func<string?> PresenterOwner { get; private init; } = null!;

    /// <summary><c>HandbookApi.RegisterPresenter(ownerModId, isOpened, open, openPage, selectTab, close)</c>.</summary>
    public Func<string, Func<bool>, Action<string?>, Func<string, bool>, Action<string>, Action, IDisposable> RegisterPresenter { get; private init; } = null!;

    /// <summary>Optional <c>HandbookApi.IsBookmarked(pageCode)</c>; null when this EvenBetterHandbook has no bookmarks.</summary>
    public Func<string, bool>? IsBookmarked { get; private init; }

    /// <summary>Optional <c>HandbookApi.SetBookmarked(pageCode, bookmarked)</c>; null when this EvenBetterHandbook has no bookmarks.</summary>
    public Action<string, bool>? SetBookmarked { get; private init; }

    /// <summary>
    /// Optional <c>HandbookApi.ResetRowTextures()</c>: EvenBetterHandbook drops the list row textures of its pages (safely per page type;
    /// they rebuild on the next draw), for a theme change. Null when this EvenBetterHandbook lacks it: rows keep their textures until
    /// EvenBetterHandbook rebuilds them. BetterUIX never disposes EvenBetterHandbook's pages itself.
    /// </summary>
    public Action? ResetRowTextures { get; private init; }

    /// <summary>Whether the bookmark members are bound (the window then shows the bookmark toggle on a page).</summary>
    public bool HasBookmarks => IsBookmarked is not null && SetBookmarked is not null;

    /// <summary>
    /// Finds and binds the API: null when EvenBetterHandbook's assembly or API type is not loaded (no log), or when the version or a
    /// required member does not match (one Warning). Never throws. Call once per game session.
    /// </summary>
    public static EvenBetterHandbookApi? TryBind(ILogger logger)
    {
        Type? type = FindType();
        return type is null ? null : Bind(type, logger);
    }

    private static Type? FindType()
    {
        const string TypeName = UixEvenBetterHandbook.ApiTypeName;
        try
        {
            if (Type.GetType(TypeName + ", " + UixEvenBetterHandbook.ApiAssemblyName, throwOnError: false) is { } direct)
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
                    // An assembly that cannot list its types is not EvenBetterHandbook.
                }
            }
        }
        catch (Exception)
        {
            // Treated as not loaded.
        }
        return null;
    }

    private static EvenBetterHandbookApi? Bind(Type type, ILogger logger)
    {
        try
        {
            const BindingFlags Static = BindingFlags.Public | BindingFlags.Static;
            FieldInfo? version = type.GetField("Version", Static);
            object? value = version is { IsLiteral: true } ? version.GetRawConstantValue() : version?.GetValue(null);
            if (value is not int v || v != UixEvenBetterHandbook.ApiVersion)
            {
                Warn(logger, $"its Version is {value ?? "missing"}, BetterUIX understands {UixEvenBetterHandbook.ApiVersion}");
                return null;
            }
            EventInfo changed = type.GetEvent("Changed", Static) ?? throw new MissingMemberException(UixEvenBetterHandbook.ApiTypeName + ".Changed is missing");
            var api = new EvenBetterHandbookApi
            {
                IsActive = Getter<Func<bool>>(type, "IsActive"),
                IsReady = Getter<Func<bool>>(type, "IsReady"),
                Revision = Getter<Func<long>>(type, "Revision"),
                AddChanged = Create<Action<Action>>(changed.GetAddMethod() ?? throw new MissingMemberException("Changed has no add accessor")),
                RemoveChanged = Create<Action<Action>>(changed.GetRemoveMethod() ?? throw new MissingMemberException("Changed has no remove accessor")),
                GetStatus = Method<Func<(string, int, int, string)>>(type, "GetStatus"),
                GetTabs = Method<Func<IReadOnlyList<(string?, string, float)>>>(type, "GetTabs"),
                Search = Method<Func<string?, string?, int, (IReadOnlyList<GuiHandbookPage>, int)>>(type, "Search", typeof(string), typeof(string), typeof(int)),
                HasPage = Method<Func<string, bool>>(type, "HasPage", typeof(string)),
                TryGetPage = Method<Func<string, GuiHandbookPage?>>(type, "TryGetPage", typeof(string)),
                GetAllStacks = Method<Func<ItemStack[]>>(type, "GetAllStacks"),
                PresenterOwner = Getter<Func<string?>>(type, "PresenterOwner"),
                RegisterPresenter = Method<Func<string, Func<bool>, Action<string?>, Func<string, bool>, Action<string>, Action, IDisposable>>(type,
                    "RegisterPresenter", typeof(string), typeof(Func<bool>), typeof(Action<string>), typeof(Func<string, bool>), typeof(Action<string>),
                    typeof(Action)),
                IsBookmarked = Optional<Func<string, bool>>(type, "IsBookmarked", typeof(string)),
                SetBookmarked = Optional<Action<string, bool>>(type, "SetBookmarked", typeof(string), typeof(bool)),
                ResetRowTextures = Optional<Action>(type, "ResetRowTextures"),
            };
            if (!api.HasBookmarks)
            {
                logger.Notification("[BetterUIX] EvenBetterHandbook skin: this EvenBetterHandbook offers no bookmarks (IsBookmarked / SetBookmarked); "
                    + "the handbook pages show no bookmark toggle.");
            }
            return api;
        }
        catch (Exception ex)
        {
            Warn(logger, ex is MissingMemberException or ArgumentException ? ex.Message : ex.GetType().Name + ": " + ex.Message);
            return null;
        }
    }

    private static T Create<T>(MethodInfo method) where T : Delegate => (T)Delegate.CreateDelegate(typeof(T), method);

    private static T Getter<T>(Type type, string name) where T : Delegate
        => Create<T>(type.GetProperty(name, BindingFlags.Public | BindingFlags.Static)?.GetGetMethod()
            ?? throw new MissingMemberException(UixEvenBetterHandbook.ApiTypeName + "." + name + " is missing"));

    private static MethodInfo? Find(Type type, string name, Type[] parameters)
        => type.GetMethod(name, BindingFlags.Public | BindingFlags.Static, null, parameters, null);

    private static T Method<T>(Type type, string name, params Type[] parameters) where T : Delegate
        => Create<T>(Find(type, name, parameters)
            ?? throw new MissingMemberException(UixEvenBetterHandbook.ApiTypeName + "." + name + "("
                + string.Join(", ", Array.ConvertAll(parameters, p => p.Name)) + ") is missing"));

    /// <summary>An optional member: null when missing or of another signature (no log; the caller reports the feature as off).</summary>
    private static T? Optional<T>(Type type, string name, params Type[] parameters) where T : Delegate
    {
        if (Find(type, name, parameters) is not { } method)
        {
            return null;
        }
        try
        {
            return Create<T>(method);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static void Warn(ILogger logger, string detail)
        => logger.Warning("[BetterUIX] EvenBetterHandbook API ({0}) not usable: {1}. EvenBetterHandbook keeps its own handbook window.",
            UixEvenBetterHandbook.ApiTypeName, detail);
}
