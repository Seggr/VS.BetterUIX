using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// BetterMods 1.2.8+ puts its own close X on the Mods screen (<c>NativeModManagerLayout.CloseKey</c> / <c>HasOwnClose(object)</c>,
/// element type <c>GuiElementCloseButton</c>). BetterUIX reads those OPTIONALLY: they must never become part of a required contract,
/// or every older BetterMods (1.2.7 and below) would lose the whole restyle.
/// </summary>
public class BetterModsOptionalCloseContractTests
{
    internal const string NativeLayout = "BetterMods.Gui.NativeModManagerLayout";
    internal const string CloseButton = "BetterMods.Gui.GuiElementCloseButton";
    private static readonly string[] OptionalMembers = { "CloseKey", "HasOwnClose" };

    private static IEnumerable<(string Name, IReadOnlyList<(string Type, string Member)> Members)> RequiredLists()
    {
        yield return ("UixModsScreenContract", UixModsScreenContract.Members);
        yield return ("UixModManagerContract", UixModManagerContract.Members);
        foreach ((string name, IReadOnlyList<(string Type, string Member)> members, int _) in UixBetterModsPopupContractTests.Lists())
        {
            yield return ("UixBetterModsPopupContract." + name, members);
        }
    }

    private static bool IsOptionalClose(string type, string member)
        => type == NativeLayout || type == CloseButton || OptionalMembers.Contains(member);

    [Fact]
    public void NoRequiredContract_NamesTheOptionalCloseMembers()
    {
        string[] offenders = RequiredLists()
            .SelectMany(l => l.Members.Where(m => IsOptionalClose(m.Type, m.Member)).Select(m => $"{l.Name}: {m.Type}.{m.Member}"))
            .ToArray();
        Assert.True(offenders.Length == 0, $"Optional close members found in a required contract: [{string.Join(", ", offenders)}]");
    }

    [Fact]
    public void BetterModsWithoutOwnClose_StillSatisfiesTheRequiredContracts()
    {
        Func<string, string, bool> olderBetterMods = (t, m) => !IsOptionalClose(t, m);
        Assert.Empty(UixModsScreenContract.Missing(olderBetterMods));
        Assert.Empty(UixModManagerContract.Missing(olderBetterMods));
    }

    /// <summary>
    /// When the installed BetterMods has the close X, it has all three parts, and CloseKey is a string CONST (the bridge reads it with
    /// GetRawConstantValue; a static readonly would silently read as "no own close"). An installed BetterMods without it passes.
    /// </summary>
    [BetterModsInstalledFact]
    public void InstalledBetterMods_CloseParts_AllOrNothing_KeyIsStringConst()
    {
        BetterModsMetadata m = BetterModsMetadata.Instance;
        bool key = m.HasMember(NativeLayout, "CloseKey");
        bool has = m.HasMember(NativeLayout, "HasOwnClose");
        bool type = m.HasMember(CloseButton, ".ctor");
        Assert.True(key == has && has == type,
            $"BetterMods close X parts out of step in {m.Source}: CloseKey={key}, HasOwnClose={has}, GuiElementCloseButton={type}");
        if (key)
        {
            Assert.True(m.Constant(NativeLayout, "CloseKey") is string { Length: > 0 },
                $"{NativeLayout}.CloseKey is not a non-empty string const in {m.Source}");
        }
    }
}

/// <summary>
/// The mod's <c>BetterModsBridge</c> tolerates a BetterMods without its own close X: the optional members resolve to null / false and
/// nothing throws. Loads the built mod dll (game install required); the bridge is built uninitialized, so only the optional close
/// members are set (the full constructor needs a complete BetterMods and is not reachable here).
/// </summary>
public sealed class BetterModsBridgeOptionalCloseTests
{
    private const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private const BindingFlags Static = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

    private static readonly Lazy<Type> Bridge = new(() =>
    {
        var context = new MainMenuApiGuardTests.GameLoadContext(MainMenuApiGuardTests.GameDir);
        Assembly mod = context.LoadFromAssemblyPath(MainMenuApiGuardTests.FindModAssembly());
        return mod.GetType("BetterUIX.Vanilla.MainMenu.ModsScreen.BetterModsBridge", throwOnError: true)!;
    });

    public static class StubLayoutWithClose
    {
        public const string CloseKey = "bettermods-close";

        public static bool HasOwnClose(object composer) => composer is not null;
    }

    public static class StubLayoutWithoutClose
    {
        public const int Version = 1;
    }

    public static class StubLayoutReadonlyKey
    {
        public static readonly string CloseKey = "bettermods-close";
    }

    private sealed class StubCloseElement
    {
    }

    private static object NewBridge() => RuntimeHelpers.GetUninitializedObject(Bridge.Value);

    private static GuiComposer NewComposer() => (GuiComposer)RuntimeHelpers.GetUninitializedObject(typeof(GuiComposer));

    private static void Set(object bridge, string field, object? value)
        => (Bridge.Value.GetField(field, Instance) ?? throw new MissingFieldException(Bridge.Value.FullName, field)).SetValue(bridge, value);

    private static void SetOptional(object bridge, Func<object, bool>? hasOwnClose, string? closeKey, Type? closeType)
    {
        Set(bridge, "hasOwnClose", hasOwnClose);
        Set(bridge, "<CloseKey>k__BackingField", closeKey);
        Set(bridge, "<CloseButtonType>k__BackingField", closeType);
    }

    private static bool HasOwnClose(object bridge, GuiComposer? composer)
        => (bool)Bridge.Value.GetMethod("HasOwnClose", Instance)!.Invoke(bridge, new object?[] { composer })!;

    private static object? OwnClose(object bridge, GuiComposer? composer)
        => Bridge.Value.GetMethod("OwnClose", Instance)!.Invoke(bridge, new object?[] { composer });

    private static object? Get(object bridge, string property) => Bridge.Value.GetProperty(property, Instance)!.GetValue(bridge);

    private static object? CallStatic(string method, params object?[] args)
        => (Bridge.Value.GetMethod(method, Static) ?? throw new MissingMethodException(Bridge.Value.FullName, method)).Invoke(null, args);

    [GameInstalledFact]
    public void CloseButtonTypeName_IsBetterModsCloseElement()
    {
        FieldInfo f = Bridge.Value.GetField("CloseButtonTypeName", Static)!;
        Assert.Equal(BetterModsOptionalCloseContractTests.CloseButton, f.GetRawConstantValue());
    }

    [GameInstalledFact]
    public void WithoutOptionalMembers_NoOwnClose_NoKey_NoType_NoThrow()
    {
        object bridge = NewBridge();
        SetOptional(bridge, null, null, null);
        Assert.Null(Get(bridge, "CloseKey"));
        Assert.Null(Get(bridge, "CloseButtonType"));
        Assert.False(HasOwnClose(bridge, null));
        Assert.False(HasOwnClose(bridge, NewComposer()));
        Assert.Null(OwnClose(bridge, null));
        Assert.Null(OwnClose(bridge, NewComposer()));
    }

    [GameInstalledFact]
    public void HasOwnCloseResolved_FollowsTheOptionalMember()
    {
        object without = NewBridge();
        SetOptional(without, null, "bettermods-close", typeof(StubCloseElement));
        Assert.Equal(false, Get(without, "HasOwnCloseResolved"));

        object with = NewBridge();
        SetOptional(with, _ => false, null, null);
        Assert.Equal(true, Get(with, "HasOwnCloseResolved"));
    }

    [GameInstalledFact]
    public void HasOwnClose_DelegatesToBetterMods_PerComposer()
    {
        GuiComposer mine = NewComposer();
        object bridge = NewBridge();
        SetOptional(bridge, c => ReferenceEquals(c, mine), "bettermods-close", typeof(StubCloseElement));
        Assert.True(HasOwnClose(bridge, mine));
        Assert.False(HasOwnClose(bridge, NewComposer()));
        Assert.False(HasOwnClose(bridge, null));
    }

    [GameInstalledFact]
    public void HasOwnClose_BetterModsThrows_False()
    {
        object bridge = NewBridge();
        SetOptional(bridge, _ => throw new InvalidOperationException("boom"), "bettermods-close", typeof(StubCloseElement));
        Assert.False(HasOwnClose(bridge, NewComposer()));
        Assert.Null(OwnClose(bridge, NewComposer()));
    }

    [GameInstalledFact]
    public void OwnClose_NoOwnCloseOnThisComposer_Null()
    {
        object bridge = NewBridge();
        SetOptional(bridge, _ => false, "bettermods-close", typeof(StubCloseElement));
        Assert.Null(OwnClose(bridge, NewComposer()));
    }

    [GameInstalledFact]
    public void OwnClose_KeyOrTypeMissing_Null()
    {
        object noKey = NewBridge();
        SetOptional(noKey, _ => true, null, typeof(StubCloseElement));
        Assert.Null(OwnClose(noKey, NewComposer()));

        object noType = NewBridge();
        SetOptional(noType, _ => true, "bettermods-close", null);
        Assert.Null(OwnClose(noType, NewComposer()));
    }

    [GameInstalledFact]
    public void OwnClose_ElementLookupFails_Null_NoThrow()
    {
        // An uninitialized composer has no element table: GetElement fails, which OwnClose must swallow.
        object bridge = NewBridge();
        SetOptional(bridge, _ => true, "bettermods-close", typeof(StubCloseElement));
        Assert.Null(OwnClose(bridge, NewComposer()));
    }

    [GameInstalledFact]
    public void OptionalType_BetterModsTypeAbsent_Null()
    {
        Assert.Null(CallStatic("OptionalType", "BetterMods.Gui.NoSuchType_" + Guid.NewGuid().ToString("N")));
    }

    [GameInstalledFact]
    public void OptionalConst_PresentStringConst_Read()
    {
        Assert.Equal("bettermods-close", CallStatic("OptionalConst", typeof(StubLayoutWithClose), "CloseKey"));
    }

    [GameInstalledFact]
    public void OptionalConst_MemberMissing_Null()
    {
        Assert.Null(CallStatic("OptionalConst", typeof(StubLayoutWithoutClose), "CloseKey"));
    }

    [GameInstalledFact]
    public void OptionalConst_NotAConst_Null_NoThrow()
    {
        Assert.Null(CallStatic("OptionalConst", typeof(StubLayoutReadonlyKey), "CloseKey"));
        Assert.Null(CallStatic("OptionalConst", typeof(StubLayoutWithoutClose), "Version"));
    }
}
