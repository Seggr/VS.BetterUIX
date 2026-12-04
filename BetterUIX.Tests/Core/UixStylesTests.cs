using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Core;

public class UixStateStylesTests
{
    private static readonly UixVisual N = new UixVisual { Opacity = 0.1f };
    private static readonly UixVisual H = new UixVisual { Opacity = 0.2f };
    private static readonly UixVisual A = new UixVisual { Opacity = 0.3f };
    private static readonly UixVisual D = new UixVisual { Opacity = 0.4f };

    [Theory]
    [InlineData(UixInteractionState.Normal, 0.1f)]
    [InlineData(UixInteractionState.Hover, 0.2f)]
    [InlineData(UixInteractionState.Active, 0.3f)]
    [InlineData(UixInteractionState.Disabled, 0.4f)]
    [InlineData(UixInteractionState.Focused, 0.1f)]
    public void Resolve_PicksStateAndFocusedFallsBackToNormal(UixInteractionState state, float opacity)
    {
        var styles = new UixStateStyles(N, H, A, D);
        Assert.Equal(opacity, styles.Resolve(state).Opacity);
    }

    [Fact]
    public void Uniform_UsesSameVisualEverywhere()
    {
        UixStateStyles s = UixStateStyles.Uniform(H);
        Assert.Equal(H, s.Normal);
        Assert.Equal(H, s.Hover);
        Assert.Equal(H, s.Active);
        Assert.Equal(H, s.Disabled);
    }
}

public class UixVariantTests
{
    [Fact]
    public void Resolve_CachesPerThemeInstance()
    {
        int builds = 0;
        var variant = new UixVariant("test", _ => { builds++; return UixStateStyles.Uniform(new UixVisual()); });
        UixTheme a = UixDefaultTheme.Dark;
        UixTheme b = a with { }; // equal by value, different instance

        UixStateStyles first = variant.Resolve(a);
        Assert.Same(first, variant.Resolve(a));
        Assert.Equal(1, builds);

        variant.Resolve(b);
        Assert.Equal(2, builds);

        variant.Resolve(a);
        Assert.Equal(3, builds);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Ctor_RequiresName(string? name)
    {
        Assert.Throws<ArgumentException>(() => new UixVariant(name!, _ => UixStateStyles.Uniform(new UixVisual())));
    }

    [Fact]
    public void Ctor_RequiresBuild_ResolveRequiresTheme()
    {
        Assert.Throws<ArgumentNullException>(() => new UixVariant("x", null!));
        var v = new UixVariant("x", _ => UixStateStyles.Uniform(new UixVisual()));
        Assert.Equal("x", v.Name);
        Assert.Throws<ArgumentNullException>(() => v.Resolve(null!));
    }
}

[Collection(GlobalStateCollection.Name)]
public sealed class UixStyleRegistryTests : IDisposable
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    public UixStyleRegistryTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    [Theory]
    [InlineData("button.primary")]
    [InlineData("button.secondary")]
    [InlineData("button.outline")]
    [InlineData("button.ghost")]
    [InlineData("button.danger")]
    [InlineData("card")]
    [InlineData("card.raised")]
    [InlineData("BUTTON.Primary")]
    public void BuiltIns_Exist(string name)
    {
        Assert.True(UixStyleRegistry.TryGet(name, out UixVariant variant));
        Assert.NotNull(variant);
    }

    [Fact]
    public void BuiltIns_ResolveToStyleFunctions()
    {
        Assert.Equal(UixButtonStyles.For(UixButtonVariant.Danger, Theme), UixStyleRegistry.Resolve("button.danger", Theme));
        Assert.Equal(UixCardStyles.Card(Theme, raised: true), UixStyleRegistry.Resolve("card.raised", Theme));
        Assert.Equal(UixCardStyles.Card(Theme, raised: false), UixStyleRegistry.Resolve("card", Theme));
    }

    [Fact]
    public void Register_ReplacesExistingEntry()
    {
        UixStateStyles custom = UixStateStyles.Uniform(new UixVisual { Opacity = 0.25f });
        UixStyleRegistry.Register("button.primary", _ => custom);
        Assert.Same(custom, UixStyleRegistry.Resolve("button.primary", Theme));
    }

    [Fact]
    public void Register_AddsNewClass()
    {
        UixStateStyles custom = UixStateStyles.Uniform(new UixVisual { Opacity = 0.75f });
        UixStyleRegistry.Register("my.class", _ => custom);
        Assert.Same(custom, UixStyleRegistry.Resolve("my.class", Theme));
    }

    [Fact]
    public void Resolve_UnknownClassThrows()
    {
        Assert.False(UixStyleRegistry.TryGet("no.such.class", out _));
        Assert.Throws<KeyNotFoundException>(() => UixStyleRegistry.Resolve("no.such.class", Theme));
    }

    [Fact]
    public void ResetToBuiltIns_RestoresBuiltInsAndDropsCustom()
    {
        UixStyleRegistry.Register("button.primary", _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.25f }));
        UixStyleRegistry.Register("my.class", _ => UixStateStyles.Uniform(new UixVisual()));

        UixStyleRegistry.ResetToBuiltIns();

        Assert.False(UixStyleRegistry.TryGet("my.class", out _));
        Assert.Equal(UixButtonStyles.For(UixButtonVariant.Primary, Theme), UixStyleRegistry.Resolve("button.primary", Theme));
    }

    [Fact]
    public void Register_InvalidArgumentsThrow()
    {
        Assert.Throws<ArgumentException>(() => UixStyleRegistry.Register("", _ => UixStateStyles.Uniform(new UixVisual())));
        Assert.Throws<ArgumentNullException>(() => UixStyleRegistry.Register("x", null!));
    }
}
