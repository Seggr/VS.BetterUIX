using System;
using BetterUIX.Api;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Api;

/// <summary>
/// Retained (modder API) classes of <see cref="UixStyleRegistry"/>: they survive <see cref="UixStyleRegistry.ResetToBuiltIns"/>, so every
/// test removes its owners' classes again (global registry state; never parallel).
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixStyleRegistryRetainedTests : IDisposable
{
    private const string OwnerA = "uixretaineda";
    private const string OwnerB = "uixretainedb";
    private static readonly UixTheme Dark = UixDefaultTheme.Dark;

    public UixStyleRegistryRetainedTests() => Cleanup();

    public void Dispose() => Cleanup();

    private static void Cleanup()
    {
        UixStyleRegistry.RemoveRetained(OwnerA);
        UixStyleRegistry.RemoveRetained(OwnerB);
        UixStyleRegistry.ResetToBuiltIns();
    }

    private static UixStateStyles Opacity(float o) => UixStateStyles.Uniform(new UixVisual { Opacity = o });

    [Fact]
    public void Retained_SurvivesReset_PlainRegisterDoesNot()
    {
        UixStyleRegistry.RegisterRetained(OwnerA, OwnerA + ":panel", _ => Opacity(0.25f));
        UixStyleRegistry.Register("uixretained.plain", _ => Opacity(0.5f));

        UixStyleRegistry.ResetToBuiltIns();

        Assert.True(UixStyleRegistry.TryGet(OwnerA + ":panel", out _));
        Assert.Equal(0.25f, UixStyleRegistry.Resolve(OwnerA + ":panel", Dark).Normal.Opacity);
        Assert.False(UixStyleRegistry.TryGet("uixretained.plain", out _));
        Assert.True(UixStyleRegistry.TryGet("card", out _)); // built-ins restored alongside
    }

    [Fact]
    public void Retained_ReRegister_ReplacesAndStillSurvivesReset()
    {
        string name = OwnerA + ":panel";
        UixStyleRegistry.RegisterRetained(OwnerA, name, _ => Opacity(0.1f));
        UixStyleRegistry.RegisterRetained(OwnerA, name, _ => Opacity(0.2f));
        Assert.Equal(0.2f, UixStyleRegistry.Resolve(name, Dark).Normal.Opacity);
        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(0.2f, UixStyleRegistry.Resolve(name, Dark).Normal.Opacity);
        Assert.Single(UixStyleRegistry.RetainedNames(OwnerA));
    }

    [Fact]
    public void Retained_PlainOverrideIsUndoneByReset()
    {
        string name = OwnerA + ":panel";
        UixStyleRegistry.RegisterRetained(OwnerA, name, _ => Opacity(0.1f));
        UixStyleRegistry.Register(name, _ => Opacity(0.9f)); // e.g. a style file restyling the class
        Assert.Equal(0.9f, UixStyleRegistry.Resolve(name, Dark).Normal.Opacity);
        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(0.1f, UixStyleRegistry.Resolve(name, Dark).Normal.Opacity);
    }

    [Fact]
    public void RemoveRetained_OnlyThatOwner_CaseInsensitiveOwner()
    {
        UixStyleRegistry.RegisterRetained(OwnerA, OwnerA + ":one", _ => Opacity(0.1f));
        UixStyleRegistry.RegisterRetained(OwnerA, OwnerA + ":two", _ => Opacity(0.1f));
        UixStyleRegistry.RegisterRetained(OwnerB, OwnerB + ":one", _ => Opacity(0.1f));

        Assert.Equal(2, UixStyleRegistry.RemoveRetained(OwnerA.ToUpperInvariant()));

        Assert.False(UixStyleRegistry.TryGet(OwnerA + ":one", out _));
        Assert.False(UixStyleRegistry.TryGet(OwnerA + ":two", out _));
        Assert.True(UixStyleRegistry.TryGet(OwnerB + ":one", out _));
        Assert.Empty(UixStyleRegistry.RetainedNames(OwnerA));
        Assert.Equal(new[] { OwnerB + ":one" }, UixStyleRegistry.RetainedNames(OwnerB));
        Assert.Equal(0, UixStyleRegistry.RemoveRetained(OwnerA));

        // Removed classes do not come back on reset.
        UixStyleRegistry.ResetToBuiltIns();
        Assert.False(UixStyleRegistry.TryGet(OwnerA + ":one", out _));
        Assert.True(UixStyleRegistry.TryGet(OwnerB + ":one", out _));
    }

    [Fact]
    public void RemoveRetained_UnknownOwner_ZeroAndBuiltInsUntouched()
    {
        Assert.Equal(0, UixStyleRegistry.RemoveRetained("nobodyhere"));
        Assert.True(UixStyleRegistry.TryGet("card", out _));
        Assert.True(UixStyleRegistry.TryGet("button.primary", out _));
    }

    [Fact]
    public void RegisterRetained_NullArgs_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixStyleRegistry.RegisterRetained(null!, "a:b", _ => Opacity(1f)));
        Assert.Throws<ArgumentNullException>(() => UixStyleRegistry.RegisterRetained(OwnerA, null!, _ => Opacity(1f)));
        Assert.Throws<ArgumentNullException>(() => UixStyleRegistry.RegisterRetained(OwnerA, OwnerA + ":x", null!));
        Assert.Empty(UixStyleRegistry.RetainedNames(OwnerA));
    }
}

/// <summary>
/// The style half of the <see cref="BetterUixApi"/> facade (works without a game session) plus its no-session behaviour.
/// API classes survive <see cref="UixStyleRegistry.ResetToBuiltIns"/>, so each test unregisters its mods' classes.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class BetterUixApiStyleTests : IDisposable
{
    private const string Mod = "uixapitesta";
    private const string Other = "uixapitestb";
    private static readonly UixTheme Dark = UixDefaultTheme.Dark;

    public BetterUixApiStyleTests() => Cleanup();

    public void Dispose() => Cleanup();

    private static void Cleanup()
    {
        BetterUixApi.UnregisterStyles(Mod);
        BetterUixApi.UnregisterStyles(Other);
        UixStyleRegistry.ResetToBuiltIns();
    }

    private static UixStateStyles Opacity(float o) => UixStateStyles.Uniform(new UixVisual { Opacity = o });

    [Fact]
    public void RegisterStyle_Valid_ResolvesListsAndSurvivesReset()
    {
        Assert.True(BetterUixApi.RegisterStyle(Mod, Mod + ":panel", _ => Opacity(0.3f)));
        Assert.Equal(0.3f, UixStyleRegistry.Resolve(Mod + ":panel", Dark).Normal.Opacity);
        Assert.Equal(new[] { Mod + ":panel" }, BetterUixApi.RegisteredStyles(Mod));

        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(0.3f, UixStyleRegistry.Resolve(Mod + ":panel", Dark).Normal.Opacity);
    }

    [Fact]
    public void RegisterStyle_ModIdNormalised_ClassNameCaseInsensitive()
    {
        Assert.True(BetterUixApi.RegisterStyle("  UixApiTestA ", "UIXAPITESTA:Panel.Big", _ => Opacity(0.4f)));
        Assert.True(UixStyleRegistry.TryGet(Mod + ":panel.big", out _));
        Assert.Single(BetterUixApi.RegisteredStyles(Mod));
        Assert.Single(BetterUixApi.RegisteredStyles("UIXAPITESTA"));
    }

    [Theory]
    [InlineData("panel")]
    [InlineData("card")]
    [InlineData("button.primary")]
    [InlineData("uixapitestb:panel")]
    [InlineData("uixapitesta:")]
    [InlineData("uixapitesta:bad name")]
    [InlineData("uixapitesta:a:b")]
    [InlineData("")]
    public void RegisterStyle_BadClassName_Rejected(string className)
    {
        UixStateStyles builtInCard = UixStyleRegistry.Resolve("card", Dark);
        Assert.False(BetterUixApi.RegisterStyle(Mod, className, _ => Opacity(0.9f)));
        Assert.Empty(BetterUixApi.RegisteredStyles(Mod));
        Assert.Equal(builtInCard.Normal, UixStyleRegistry.Resolve("card", Dark).Normal); // built-in untouched
    }

    [Fact]
    public void RegisterStyle_NullClassName_Rejected()
    {
        Assert.False(BetterUixApi.RegisterStyle(Mod, (string)null!, _ => Opacity(0.9f)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1mod")]
    [InlineData("my-mod")]
    public void RegisterStyle_BadModId_Rejected(string? modId)
    {
        Assert.False(BetterUixApi.RegisterStyle(modId!, "mymod:panel", _ => Opacity(0.9f)));
        Assert.False(UixStyleRegistry.TryGet("mymod:panel", out _));
    }

    [Fact]
    public void RegisterStyle_NullBuild_Rejected()
    {
        Assert.False(BetterUixApi.RegisterStyle(Mod, Mod + ":panel", (Func<UixTheme, UixStateStyles>)null!));
        Assert.False(UixStyleRegistry.TryGet(Mod + ":panel", out _));
    }

    [Fact]
    public void RegisterStyle_CannotTakeOverAnotherModsClass()
    {
        Assert.True(BetterUixApi.RegisterStyle(Other, Other + ":panel", _ => Opacity(0.2f)));
        Assert.False(BetterUixApi.RegisterStyle(Mod, Other + ":panel", _ => Opacity(0.8f)));
        Assert.Equal(0.2f, UixStyleRegistry.Resolve(Other + ":panel", Dark).Normal.Opacity);
        Assert.Empty(BetterUixApi.RegisteredStyles(Mod));
    }

    [Fact]
    public void RegisterStyle_Again_Replaces()
    {
        Assert.True(BetterUixApi.RegisterStyle(Mod, Mod + ":panel", _ => Opacity(0.2f)));
        Assert.True(BetterUixApi.RegisterStyle(Mod, Mod + ":panel", _ => Opacity(0.6f)));
        Assert.Equal(0.6f, UixStyleRegistry.Resolve(Mod + ":panel", Dark).Normal.Opacity);
        Assert.Single(BetterUixApi.RegisteredStyles(Mod));
    }

    [Fact]
    public void RegisterStyle_ThrowingBuild_FallsBackToCardStyle()
    {
        Assert.True(BetterUixApi.RegisterStyle(Mod, Mod + ":broken", _ => throw new InvalidOperationException("boom")));
        UixStateStyles s = UixStyleRegistry.Resolve(Mod + ":broken", Dark);
        UixStateStyles card = UixCardStyles.Card(Dark, raised: false);
        Assert.Equal(card.Normal, s.Normal);
        Assert.Equal(card.Hover, s.Hover);
        Assert.Equal(card.Active, s.Active);
        Assert.Equal(card.Disabled, s.Disabled);
    }

    [Fact]
    public void RegisterStyle_BuildIsThemeAware()
    {
        Assert.True(BetterUixApi.RegisterStyle(Mod, Mod + ":brand", t => UixStateStyles.Uniform(new UixVisual { FillFrom = t.Colors.Primary })));
        UixTheme red = Dark with { Colors = Dark.Colors with { Primary = UixColor.FromHex("#ff0000") } };
        Assert.Equal(UixColor.FromHex("#ff0000"), UixStyleRegistry.Resolve(Mod + ":brand", red).Normal.FillFrom);
        Assert.Equal(Dark.Colors.Primary, UixStyleRegistry.Resolve(Mod + ":brand", Dark).Normal.FillFrom);
    }

    // ---------- Document overload ----------

    [Fact]
    public void RegisterDocument_Null_False()
    {
        Assert.False(BetterUixApi.RegisterStyle(Mod, (UixStyleDocument)null!));
    }

    [Fact]
    public void RegisterDocument_UnknownBase_FalseAndNothingRegistered()
    {
        var doc = new UixStyleDocument(Mod + ":orphan") { Base = "no.such.class" };
        Assert.False(BetterUixApi.RegisterStyle(Mod, doc));
        Assert.False(UixStyleRegistry.TryGet(Mod + ":orphan", out _));
        Assert.Empty(BetterUixApi.RegisteredStyles(Mod));
    }

    [Fact]
    public void RegisterDocument_BadName_False()
    {
        Assert.False(BetterUixApi.RegisterStyle(Mod, new UixStyleDocument("card") { Normal = new UixVisualSpec { BorderWidth = 9f } }));
        Assert.False(BetterUixApi.RegisterStyle(Mod, new UixStyleDocument(Other + ":x")));
        Assert.Empty(BetterUixApi.RegisteredStyles(Mod));
        Assert.NotEqual(9f, UixStyleRegistry.Resolve("card", Dark).Normal.BorderWidth);
    }

    [Fact]
    public void RegisterDocument_WithBuiltInBase_StartsFromIt_AndSurvivesReset()
    {
        var doc = new UixStyleDocument(Mod + ":card.thick") { Base = "card", Normal = new UixVisualSpec { BorderWidth = 3f } };
        Assert.True(BetterUixApi.RegisterStyle(Mod, doc));

        UixStateStyles baseStyles = UixStyleRegistry.Resolve("card", Dark);
        UixStateStyles s = UixStyleRegistry.Resolve(Mod + ":card.thick", Dark);
        Assert.Equal(baseStyles.Normal with { BorderWidth = 3f }, s.Normal);

        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(baseStyles.Normal with { BorderWidth = 3f }, UixStyleRegistry.Resolve(Mod + ":card.thick", Dark).Normal);
    }

    [Fact]
    public void RegisterDocument_BaseMayBeOwnEarlierApiClass()
    {
        Assert.True(BetterUixApi.RegisterStyle(Mod, Mod + ":parent", _ => Opacity(0.7f)));
        var doc = new UixStyleDocument(Mod + ":child") { Base = Mod + ":parent", Hover = new UixVisualSpec { OffsetY = 2f } };
        Assert.True(BetterUixApi.RegisterStyle(Mod, doc));
        UixStateStyles s = UixStyleRegistry.Resolve(Mod + ":child", Dark);
        Assert.Equal(0.7f, s.Normal.Opacity);
        Assert.Equal(2f, s.Hover.OffsetY);
    }

    // ---------- Unregister / names ----------

    [Fact]
    public void UnregisterStyles_RemovesOnlyThatMod()
    {
        BetterUixApi.RegisterStyle(Mod, Mod + ":a", _ => Opacity(0.1f));
        BetterUixApi.RegisterStyle(Mod, Mod + ":b", _ => Opacity(0.1f));
        BetterUixApi.RegisterStyle(Other, Other + ":a", _ => Opacity(0.1f));

        Assert.Equal(2, BetterUixApi.UnregisterStyles(" UIXAPITESTA "));
        Assert.False(UixStyleRegistry.TryGet(Mod + ":a", out _));
        Assert.True(UixStyleRegistry.TryGet(Other + ":a", out _));
        Assert.Equal(0, BetterUixApi.UnregisterStyles(Mod));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1bad")]
    public void UnregisterAndList_InvalidModId_ZeroAndEmpty(string? modId)
    {
        Assert.Equal(0, BetterUixApi.UnregisterStyles(modId!));
        Assert.Empty(BetterUixApi.RegisteredStyles(modId!));
    }

    [Theory]
    [InlineData("MyMod", "panel", "mymod:panel")]
    [InlineData(" mymod ", "x.y", "mymod:x.y")]
    [InlineData("MyMod", "Panel.Big_1-x", "mymod:Panel.Big_1-x")]
    [InlineData("1 Bad ", "panel", "")]
    [InlineData("my-mod", "panel", "")]
    [InlineData("mymod", null, "")]
    [InlineData("mymod", "", "")]
    [InlineData("mymod", "bad name!", "")]
    [InlineData("mymod", "a:b", "")]
    [InlineData(null, "panel", "")]
    [InlineData("", "panel", "")]
    public void StyleClassName(string? modId, string? name, string expected)
    {
        Assert.Equal(expected, BetterUixApi.StyleClassName(modId!, name!));
    }

    // ---------- No session ----------

    [Fact]
    public void NoSession_CallsAreInert()
    {
        Assert.False(BetterUixApi.IsReady);
        Assert.Equal(0, BetterUixApi.ShowToast(Mod, new UixToastRequest { Title = "hi" }));
        Assert.False(BetterUixApi.DismissToast(Mod, 1));
        BetterUixApi.DismissGroup(Mod, "g");
        BetterUixApi.DismissAllFrom(Mod);
        Assert.Null(BetterUixApi.OpenModal(Mod, new UixModalOptions { Title = "hi" }));
        Assert.Equal(0, BetterUixApi.ShowToastCore(Mod, new UixToastRequest { Title = "hi" }, null, out string? error));
        Assert.Equal(BetterUixEvents.ErrorNotReady, error);
    }

    [Fact]
    public void NoSession_ThemeIsDefaultDark_AndConstants()
    {
        Assert.Equal(UixDefaultTheme.Dark, BetterUixApi.CurrentTheme);
        Assert.Equal(UixDefaultTheme.Dark.Name ?? string.Empty, BetterUixApi.CurrentThemeName);
        Assert.True(BetterUixApi.ModToastsAllowed);
        Assert.Equal(1, BetterUixApi.ApiVersion);
        Assert.Equal("betteruix", BetterUixApi.ModId);
    }
}
