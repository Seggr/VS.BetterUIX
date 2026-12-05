using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary><see cref="UixStyleRegistry.Register(UixStyleDocument)"/> (global registry state).</summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixStyleDocumentRegistryTests : IDisposable
{
    private static readonly UixTheme Dark = UixDefaultTheme.Dark;

    public UixStyleDocumentRegistryTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    private static UixTheme WithPrimary(string hex)
        => Dark with { Colors = Dark.Colors with { Primary = UixColor.FromHex(hex) } };

    [Fact]
    public void Register_ResolvesByName()
    {
        UixStyleRegistry.Register(new UixStyleDocument("test.doc")
        {
            Normal = new UixVisualSpec { Opacity = 0.5f, BorderWidth = 2f },
        });

        Assert.True(UixStyleRegistry.TryGet("TEST.DOC", out _));
        UixStateStyles s = UixStyleRegistry.Resolve("test.doc", Dark);
        Assert.Equal(new UixVisual { Opacity = 0.5f, BorderWidth = 2f }, s.Normal);
        Assert.Equal(s.Normal, s.Hover);
    }

    [Fact]
    public void Register_TokenColoursReResolveOnThemeChange()
    {
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "test.brand", "states": { "normal": { "fill": "primary", "radius": "md" },
                                                "hover": { "fill": "lighten(primary, 0.1)" } } }
            """));

        UixTheme red = WithPrimary("#ff0000") with { Radii = Dark.Radii with { Md = 3f } };
        UixTheme green = WithPrimary("#00ff00");

        UixStateStyles r = UixStyleRegistry.Resolve("test.brand", red);
        Assert.Equal(UixColor.FromHex("#ff0000"), r.Normal.FillFrom);
        Assert.Equal(3f, r.Normal.Radius);
        Assert.Equal(UixColor.FromHex("#ff0000").Lighten(0.1f), r.Hover.FillTo);

        UixStateStyles g = UixStyleRegistry.Resolve("test.brand", green);
        Assert.Equal(UixColor.FromHex("#00ff00"), g.Normal.FillFrom);
        Assert.Equal(Dark.Radii.Md, g.Normal.Radius);
    }

    [Fact]
    public void Register_WithBuiltInBase_StartsFromIt()
    {
        UixStyleRegistry.Register(new UixStyleDocument("test.child")
        {
            Base = "button.primary",
            Hover = new UixVisualSpec { Opacity = 0.5f },
        });

        UixStateStyles builtIn = UixButtonStyles.For(UixButtonVariant.Primary, Dark);
        UixStateStyles s = UixStyleRegistry.Resolve("test.child", Dark);
        Assert.Equal(builtIn.Normal, s.Normal);
        Assert.Equal(builtIn.Hover with { Opacity = 0.5f }, s.Hover);
        Assert.Equal(builtIn.Active, s.Active);
    }

    [Fact]
    public void Register_SelfBase_RestylesOnTopOfCurrentDefinition()
    {
        UixStateStyles builtIn = UixButtonStyles.For(UixButtonVariant.Primary, Dark);
        UixStyleRegistry.Register(new UixStyleDocument("button.primary")
        {
            Base = "button.primary",
            Normal = new UixVisualSpec { BorderWidth = 3f },
        });

        UixStateStyles s = UixStyleRegistry.Resolve("button.primary", Dark);
        Assert.Equal(builtIn.Normal with { BorderWidth = 3f }, s.Normal);
        Assert.Equal(builtIn.Hover with { BorderWidth = 3f }, s.Hover);
        Assert.Equal(builtIn.Disabled with { BorderWidth = 3f }, s.Disabled);
    }

    [Fact]
    public void Register_BaseIsCapturedAtRegistration()
    {
        UixStyleRegistry.Register(new UixStyleDocument("test.parent") { Normal = new UixVisualSpec { OffsetY = 1f } });
        UixStyleRegistry.Register(new UixStyleDocument("test.child") { Base = "test.parent" });
        UixStyleRegistry.Register(new UixStyleDocument("test.parent") { Normal = new UixVisualSpec { OffsetY = 9f } });

        Assert.Equal(1f, UixStyleRegistry.Resolve("test.child", Dark).Normal.OffsetY);
    }

    [Fact]
    public void Register_UnknownBase_ThrowsKeyNotFound_AndRegistersNothing()
    {
        Assert.Throws<KeyNotFoundException>(() =>
            UixStyleRegistry.Register(new UixStyleDocument("test.orphan") { Base = "no.such.class" }));
        Assert.False(UixStyleRegistry.TryGet("test.orphan", out _));
    }

    [Fact]
    public void ResetToBuiltIns_DropsDocumentClasses()
    {
        UixStyleRegistry.Register(new UixStyleDocument("test.doc"));
        UixStyleRegistry.ResetToBuiltIns();
        Assert.False(UixStyleRegistry.TryGet("test.doc", out _));
    }

    [Fact]
    public void Loader_DefaultOverload_RegistersIntoTheRegistry()
    {
        UixStyleLoadResult result = UixStyleLoader.RegisterAll(new[]
        {
            new UixStyleSource("child.json", """{ "name": "test.child", "base": "button.primary" }"""),
            new UixStyleSource("primary.json", """{ "name": "button.primary", "states": { "normal": { "opacity": 0.5 } } }"""),
            new UixStyleSource("orphan.json", """{ "name": "test.orphan", "base": "nope" }"""),
        });

        Assert.Equal(new[] { ("button.primary", true), ("test.child", false) },
            result.Loaded.Select(l => (l.Name, l.Replaced)).ToArray());
        Assert.Equal("orphan.json", Assert.Single(result.Errors).Source);
        Assert.Equal(0.5f, UixStyleRegistry.Resolve("test.child", Dark).Normal.Opacity);
        Assert.Equal(0.5f, UixStyleRegistry.Resolve("button.primary", Dark).Normal.Opacity);
        Assert.False(UixStyleRegistry.TryGet("test.orphan", out _));
    }
}

/// <summary><see cref="UixStyleLoader.RegisterAll(IEnumerable{UixStyleSource}, Action{UixStyleDocument}, Func{string, bool})"/> with a fake registry.</summary>
public class UixStyleLoaderTests
{
    /// <summary>Mimics <see cref="UixStyleRegistry"/>: unknown base (other than itself when already present) throws.</summary>
    private sealed class FakeRegistry
    {
        public FakeRegistry(params string[] builtIns)
        {
            foreach (string name in builtIns)
            {
                Names.Add(name);
            }
        }

        public HashSet<string> Names { get; } = new(StringComparer.OrdinalIgnoreCase);

        public List<string> Order { get; } = new();

        public void Register(UixStyleDocument doc)
        {
            if (doc.Base is { } b && !Names.Contains(b))
            {
                throw new KeyNotFoundException($"unknown base '{b}'");
            }
            Names.Add(doc.Name);
            Order.Add(doc.Name);
        }

        public UixStyleLoadResult Load(params UixStyleSource[] sources) => UixStyleLoader.RegisterAll(sources, Register, Names.Contains);
    }

    private static UixStyleSource Doc(string source, string name, string? baseName = null)
        => new(source, baseName is null
            ? $$"""{ "name": "{{name}}" }"""
            : $$"""{ "name": "{{name}}", "base": "{{baseName}}" }""");

    [Fact]
    public void BadJson_IsReportedAndSkipped()
    {
        var reg = new FakeRegistry();
        UixStyleLoadResult r = reg.Load(
            new UixStyleSource("broken.json", "{ not json"),
            Doc("good.json", "good"),
            new UixStyleSource("noname.json", """{ "states": {} }"""));

        Assert.Equal(new[] { "good" }, reg.Order);
        UixLoadedStyle loaded = Assert.Single(r.Loaded);
        Assert.Equal(new UixLoadedStyle("good", "good.json", false), loaded);
        Assert.Equal(new[] { "broken.json", "noname.json" }, r.Errors.Select(e => e.Source).ToArray());
        Assert.All(r.Errors, e => Assert.False(string.IsNullOrWhiteSpace(e.Message)));
    }

    [Fact]
    public void BaseOrdering_IsIndependentOfInputOrder()
    {
        var reg = new FakeRegistry();
        UixStyleLoadResult r = reg.Load(
            Doc("c.json", "c", "b"),
            Doc("b.json", "b", "a"),
            Doc("a.json", "a"));

        Assert.Empty(r.Errors);
        Assert.Equal(new[] { "a", "b", "c" }, reg.Order);
        Assert.Equal(new[] { "a", "b", "c" }, r.Loaded.Select(l => l.Name).ToArray());
        Assert.Equal(new[] { "a.json", "b.json", "c.json" }, r.Loaded.Select(l => l.Source).ToArray());
    }

    [Fact]
    public void BaseMatching_IsCaseInsensitive()
    {
        var reg = new FakeRegistry();
        UixStyleLoadResult r = reg.Load(Doc("child.json", "child", "PARENT"), Doc("parent.json", "parent"));
        Assert.Empty(r.Errors);
        Assert.Equal(new[] { "parent", "child" }, reg.Order);
    }

    [Fact]
    public void PendingDocNamedLikeBuiltIn_IsWaitedFor()
    {
        var reg = new FakeRegistry("button.primary");
        UixStyleLoadResult r = reg.Load(
            Doc("child.json", "button.brand", "button.primary"),
            Doc("override.json", "button.primary"));

        Assert.Empty(r.Errors);
        Assert.Equal(new[] { "button.primary", "button.brand" }, reg.Order);
        Assert.Equal(new[] { new UixLoadedStyle("button.primary", "override.json", true), new UixLoadedStyle("button.brand", "child.json", false) },
            r.Loaded.ToArray());
    }

    [Fact]
    public void SelfBase_DoesNotWaitForItself()
    {
        var reg = new FakeRegistry("button.primary");
        UixStyleLoadResult r = reg.Load(
            Doc("child.json", "button.brand", "button.primary"),
            Doc("restyle.json", "button.primary", "button.primary"));

        Assert.Empty(r.Errors);
        Assert.Equal(new[] { "button.primary", "button.brand" }, reg.Order);
        Assert.True(r.Loaded.Single(l => l.Name == "button.primary").Replaced);
    }

    [Fact]
    public void Cycle_IsReportedForEveryMember()
    {
        var reg = new FakeRegistry();
        UixStyleLoadResult r = reg.Load(
            Doc("x.json", "x", "y"),
            Doc("y.json", "y", "x"),
            Doc("ok.json", "ok"));

        Assert.Equal(new[] { "ok" }, reg.Order);
        Assert.Equal(new[] { "x.json", "y.json" }, r.Errors.Select(e => e.Source).OrderBy(s => s).ToArray());
        Assert.All(r.Errors, e => Assert.Contains("cycle", e.Message));
    }

    [Fact]
    public void UnknownBase_IsReported()
    {
        var reg = new FakeRegistry();
        UixStyleLoadResult r = reg.Load(Doc("orphan.json", "orphan", "missing"));

        Assert.Empty(r.Loaded);
        UixStyleLoadError error = Assert.Single(r.Errors);
        Assert.Equal("orphan.json", error.Source);
        Assert.Contains("missing", error.Message);
    }

    [Fact]
    public void ChildOfFailedParent_IsReported()
    {
        var reg = new FakeRegistry();
        UixStyleLoadResult r = reg.Load(Doc("child.json", "child", "parent"), Doc("parent.json", "parent", "missing"));

        Assert.Empty(r.Loaded);
        Assert.Equal(new[] { "child.json", "parent.json" }, r.Errors.Select(e => e.Source).OrderBy(s => s).ToArray());
    }

    [Fact]
    public void Replaced_IsTrueOnlyForExistingNames()
    {
        var reg = new FakeRegistry("card");
        UixStyleLoadResult r = reg.Load(Doc("card.json", "card"), Doc("new.json", "fresh"), Doc("new2.json", "fresh"));

        Assert.Equal(new[] { ("card", true), ("fresh", false), ("fresh", true) },
            r.Loaded.Select(l => (l.Name, l.Replaced)).ToArray());
    }

    [Fact]
    public void Duplicates_ChildWaitsForEveryDocumentOfItsBaseName()
    {
        var reg = new FakeRegistry();
        var registered = new List<UixStyleDocument>();
        UixStyleLoadResult r = UixStyleLoader.RegisterAll(
            new[] { Doc("a1.json", "a"), Doc("child.json", "child", "a"), Doc("a2.json", "a") },
            d => { reg.Register(d); registered.Add(d); },
            reg.Names.Contains);

        Assert.Empty(r.Errors);
        Assert.Equal(new[] { "a", "a", "child" }, reg.Order);
        Assert.Equal(new[] { "a1.json", "a2.json", "child.json" }, r.Loaded.Select(l => l.Source).ToArray());
    }

    [Fact]
    public void RegisterThrowingArgumentOrInvalidOperation_IsReported()
    {
        UixStyleLoadResult r = UixStyleLoader.RegisterAll(
            new[] { Doc("a.json", "a"), Doc("b.json", "b") },
            d => throw (d.Name == "a" ? new ArgumentException("bad a") : new InvalidOperationException("bad b")),
            _ => false);

        Assert.Empty(r.Loaded);
        Assert.Equal(new[] { new UixStyleLoadError("a.json", "bad a"), new UixStyleLoadError("b.json", "bad b") }, r.Errors.ToArray());
    }

    [Fact]
    public void NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixStyleLoader.RegisterAll(null!, _ => { }, _ => false));
        Assert.Throws<ArgumentNullException>(() => UixStyleLoader.RegisterAll(Array.Empty<UixStyleSource>(), null!, _ => false));
        Assert.Throws<ArgumentNullException>(() => UixStyleLoader.RegisterAll(Array.Empty<UixStyleSource>(), _ => { }, null!));
    }
}
