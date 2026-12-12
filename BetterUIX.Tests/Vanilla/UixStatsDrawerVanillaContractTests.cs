using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The stats drawer's vanilla <c>"playerstats"</c> contract (TODO-0370), API-level:
/// <list type="bullet">
/// <item><see cref="UixStaticText"/> / <see cref="UixAdoptedStaticText"/> (test-host Controls): type, text, font, press and hit behaviour.
/// <see cref="CairoFont"/> cannot be instantiated in the test host (its type initializer loads native libcairo-2, see
/// <c>UixFontsWithOverrideTests</c>), so the <see cref="UixStaticText"/> constructor cannot run: those checks use uninitialised instances,
/// and the "own font instance" claim is checked structurally on the IL (constructor → ThemeFont → UixFonts.Create → newobj CairoFont).</item>
/// <item>A real <see cref="GuiComposer"/> built like the drawer (probe elements with the drawer's bounds; the stack left open on the
/// content box inside the viewport clip) and Gourmand 1.9.7's steps on its real <c>staticElements</c>: the elements it adds land in
/// the content, inside the clip, and nothing outside the rows moves.</item>
/// <item>Against the BUILT mod (<c>BetterUIX.dll</c> in a private <see cref="MainMenuApiGuardTests.GameLoadContext"/>, skipped without the
/// game): draw orders of the clip end / tab / follower, the tab's offset bounds, <c>MissingMember</c> on the real 1.22.7
/// <c>CharacterExtraDialogs</c> (including <c>GuiComposer.staticElements</c>), and an IL scan that nothing registers a compat hook source
/// (the drawer no longer yields to <c>ComposeExtraGuis</c> subscribers).</item>
/// </list>
/// Not covered (native Cairo or a running client): the <see cref="UixStaticText"/> constructor and its painting, the adoption
/// recompose in <c>AfterExtraGuis</c>, <c>Compose()</c> of the composer.
/// </summary>
[Collection(GlobalStateCollection.Name)] // RuntimeEnv.GUIScale
public sealed class UixStatsDrawerVanillaContractTests : IDisposable
{
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly Lazy<ModUnderTest> Mod = new(() => new ModUnderTest());

    private readonly float savedScale;
    private readonly ICoreClientAPI capi = FakeClientApi.Create();

    public UixStatsDrawerVanillaContractTests()
    {
        savedScale = RuntimeEnv.GUIScale;
        RuntimeEnv.GUIScale = 1f;
    }

    public void Dispose() => RuntimeEnv.GUIScale = savedScale;

    private static T Uninitialised<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

    private static ElementBounds Calculated(double x, double y, double w, double h, ElementBounds? parent = null)
    {
        ElementBounds b = ElementBounds.Fixed(x, y, w, h);
        if (parent is null)
        {
            b.ParentBounds = ElementBounds.Empty;
        }
        else
        {
            parent.WithChild(b);
        }
        b.CalcWorldBounds();
        return b;
    }

    // ---------- UixStaticText ----------

    [Fact]
    public void UixStaticText_IsAVanillaStaticText_WithoutHidingItsMembers()
    {
        Assert.True(typeof(GuiElementStaticText).IsAssignableFrom(typeof(UixStaticText)));
        // Mods read GuiElementTextBase.Text / Font and call SetValue on the vanilla type: nothing may be re-declared ("new") here.
        string[] hidden = typeof(UixStaticText).GetMembers(Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.Name is "Text" or "Font" or "SetValue" or "GetText" or "text")
            .Select(m => m.Name)
            .ToArray();
        Assert.Empty(hidden);
    }

    [Fact]
    public void UixStaticText_KeepsItsText_FoundByGourmandsLookup()
    {
        var label = Uninitialised<UixStaticText>();
        label.SetValue("Dairy");
        GuiElement other = Uninitialised<UixStaticText>();
        ((GuiElementStaticText)other).SetValue("Protein");

        Assert.Equal("Dairy", label.Text);
        Assert.Equal("Dairy", ((GuiElementTextBase)label).Text);
        // Gourmand's FindStaticTextElement: the first GuiElementStaticText whose Text equals the lang text.
        GuiElementStaticText? found = new[] { other, label }.OfType<GuiElementStaticText>().FirstOrDefault(s => s.Text == "Dairy");
        Assert.Same(label, found);

        label.Text = "Dairy (changed)";
        Assert.Equal("Dairy (changed)", label.GetText());
    }

    [Fact]
    public void UixStaticText_Constructor_GivesItsOwnThemeFontInstance_Structurally()
    {
        // The constructor's base call takes ThemeFont(...), which builds a NEW CairoFont through UixFonts.Create every time (not a
        // shared vanilla font), so a mod copying lastText.Font for its own text gets the theme face and changing it touches only that.
        ConstructorInfo ctor = Assert.Single(typeof(UixStaticText).GetConstructors());
        MethodInfo themeFont = typeof(UixStaticText).GetMethod("ThemeFont", Static)!;
        Assert.NotNull(themeFont);
        Assert.Contains(Calls(ctor), m => m == themeFont);
        Assert.Contains(Calls(ctor), m => m is ConstructorInfo c && c.DeclaringType == typeof(GuiElementStaticText));
        MethodInfo create = typeof(UixFonts).GetMethod(nameof(UixFonts.Create))!;
        Assert.Contains(Calls(themeFont), m => m == create);
        Assert.Contains(Calls(create), m => m is ConstructorInfo c && c.DeclaringType == typeof(CairoFont));
        Assert.Equal(typeof(CairoFont), themeFont.ReturnType);
    }

    [Fact]
    public void UixStaticText_PressInside_IsNotHandled_VanillaStaticTextIsHandled()
    {
        var label = Uninitialised<UixStaticText>();
        label.Bounds = Calculated(10, 20, 90, 20);
        var vanilla = Uninitialised<GuiElementStaticText>();
        vanilla.Bounds = Calculated(10, 20, 90, 20);

        Assert.True(label.IsPositionInside(50, 30));
        var press = new MouseEvent(50, 30);
        label.OnMouseDown(capi, press);
        Assert.False(press.Handled);

        // Vanilla's default (GuiElement.OnMouseDownOnElement) marks it handled: the override is what lets presses pass on.
        var vanillaPress = new MouseEvent(50, 30);
        vanilla.OnMouseDown(capi, vanillaPress);
        Assert.True(vanillaPress.Handled);
    }

    [Fact]
    public void UixStaticText_DrawsAtVanillaDrawOrderZero()
    {
        Assert.Equal(0.0, Uninitialised<UixStaticText>().DrawOrder);
        Assert.Equal(0.0, Uninitialised<UixStatbar>().DrawOrder);
    }

    // ---------- UixAdoptedStaticText ----------

    [Fact]
    public void UixAdoptedStaticText_BoundsAreAZeroBoxParentedToTheSource()
    {
        var source = Uninitialised<GuiElementStaticText>();
        source.Bounds = Calculated(0, 122, 90, 20);

        var adopted = new UixAdoptedStaticText(capi, source);

        Assert.Same(source, adopted.Source);
        Assert.Same(source.Bounds, adopted.Bounds.ParentBounds);
        Assert.NotSame(source.Bounds, adopted.Bounds);
        Assert.Equal(0.0, adopted.Bounds.fixedX);
        Assert.Equal(0.0, adopted.Bounds.fixedY);
        Assert.Equal(0.0, adopted.Bounds.fixedWidth);
        Assert.Equal(0.0, adopted.Bounds.fixedHeight);
        Assert.Equal(0.0, adopted.DrawOrder);
    }

    [Fact]
    public void UixAdoptedStaticText_StyleDefaults_AndArguments()
    {
        var source = Uninitialised<GuiElementStaticText>();
        source.Bounds = Calculated(0, 0, 10, 10);

        var muted = new UixAdoptedStaticText(capi, source);
        Assert.Equal(UixFormStyles.LabelMutedClass, muted.StyleClass);
        Assert.Equal(UixTextSize.Sm, muted.TextSize);
        Assert.Null(muted.Weight);
        Assert.Equal(UixFormStyles.LabelMutedClass, new UixAdoptedStaticText(capi, source, "  ").StyleClass);

        var styled = new UixAdoptedStaticText(capi, source, UixFormStyles.LabelClass, UixTextSize.Lg, UixFontWeight.Bold);
        Assert.Equal(UixFormStyles.LabelClass, styled.StyleClass);
        Assert.Equal(UixTextSize.Lg, styled.TextSize);
        Assert.Equal(UixFontWeight.Bold, styled.Weight);

        Assert.Throws<ArgumentNullException>(() => new UixAdoptedStaticText(capi, null!));
    }

    [Fact]
    public void UixAdoptedStaticText_FollowsTheSourceWhenAModShiftsIt_Once()
    {
        ElementBounds content = Calculated(10, 10, 240, 400);
        var source = Uninitialised<GuiElementStaticText>();
        source.Bounds = Calculated(0, 122, 90, 20, content);
        var adopted = new UixAdoptedStaticText(capi, source);
        adopted.Bounds.CalcWorldBounds();
        Assert.Equal(source.Bounds.renderY, adopted.Bounds.renderY, 6);

        // A mod shifts every element below a row by fixedY: the source moves, the adopter's own fixedY stays 0 and it follows.
        foreach (GuiElement e in new GuiElement[] { source, adopted })
        {
            if (e.Bounds.fixedY > 116)
            {
                e.Bounds.fixedY += 20;
            }
        }
        content.MarkDirtyRecursive();
        content.CalcWorldBounds();
        source.Bounds.CalcWorldBounds();
        adopted.Bounds.CalcWorldBounds();

        Assert.Equal(0.0, adopted.Bounds.fixedY);
        Assert.Equal(10 + 142, source.Bounds.renderY, 6);
        Assert.Equal(source.Bounds.renderY, adopted.Bounds.renderY, 6);
    }

    [Fact]
    public void UixAdoptedStaticText_IsPositionInside_UsesTheSourceBoxAndClip()
    {
        var source = Uninitialised<GuiElementStaticText>();
        source.Bounds = Calculated(10, 122, 90, 20);
        var adopted = new UixAdoptedStaticText(capi, source);
        adopted.Bounds.CalcWorldBounds();

        // Its own bounds are a zero box at the source's origin; the hit box is the source's.
        Assert.False(adopted.Bounds.PointInside(50, 130));
        Assert.True(adopted.IsPositionInside(50, 130));
        Assert.True(adopted.IsPositionInside(10, 122));
        Assert.False(adopted.IsPositionInside(200, 130));
        Assert.False(adopted.IsPositionInside(50, 160));

        // The source's clip limits it (the adopter's own InsideClipBounds is not used).
        source.InsideClipBounds = Calculated(0, 0, 40, 500);
        Assert.Null(adopted.InsideClipBounds);
        Assert.False(adopted.IsPositionInside(50, 130));
        Assert.True(adopted.IsPositionInside(20, 130));
    }

    [Fact]
    public void UixAdoptedStaticText_PrefersItsOwnClip_OverTheSources()
    {
        var source = Uninitialised<GuiElementStaticText>();
        source.Bounds = Calculated(10, 122, 90, 20);
        var adopted = new UixAdoptedStaticText(capi, source);
        adopted.Bounds.CalcWorldBounds();

        // Own clip excludes (x 50), the source's includes: own wins.
        source.InsideClipBounds = Calculated(0, 0, 500, 500);
        adopted.InsideClipBounds = Calculated(0, 0, 40, 500);
        Assert.False(adopted.IsPositionInside(50, 130));
        Assert.True(adopted.IsPositionInside(20, 130));

        // Own clip includes, the source's excludes: own wins again.
        source.InsideClipBounds = Calculated(0, 0, 40, 500);
        adopted.InsideClipBounds = Calculated(0, 0, 500, 500);
        Assert.True(adopted.IsPositionInside(50, 130));

        // Own clip never widens the box: outside the source's box stays outside.
        Assert.False(adopted.IsPositionInside(200, 130));
    }

    [Fact]
    public void Wrap_DefaultsToTrue_OnBothClassesAndTheComposerHelper()
    {
        var source = Uninitialised<GuiElementStaticText>();
        source.Bounds = Calculated(0, 0, 10, 10);
        Assert.True(new UixAdoptedStaticText(capi, source).Wrap);
        Assert.False(new UixAdoptedStaticText(capi, source, wrap: false).Wrap);

        // UixStaticText cannot be constructed in the test host (CairoFont): its constructor's default is checked instead.
        ParameterInfo staticWrap = Assert.Single(typeof(UixStaticText).GetConstructors()).GetParameters().Single(p => p.Name == "wrap");
        Assert.Equal(typeof(bool), staticWrap.ParameterType);
        Assert.True(staticWrap.HasDefaultValue);
        Assert.Equal(true, staticWrap.DefaultValue);
        Assert.NotNull(typeof(UixStaticText).GetProperty(nameof(UixStaticText.Wrap)));
        Assert.Null(typeof(UixStaticText).GetProperty(nameof(UixStaticText.Wrap))!.SetMethod);

        ParameterInfo adoptedWrap = Assert.Single(typeof(UixAdoptedStaticText).GetConstructors()).GetParameters().Single(p => p.Name == "wrap");
        Assert.Equal(true, adoptedWrap.DefaultValue);
        ParameterInfo helperWrap = typeof(UixComposerExtensions).GetMethod(nameof(UixComposerExtensions.AddUixStaticText))!
            .GetParameters().Single(p => p.Name == "wrap");
        Assert.Equal(true, helperWrap.DefaultValue);
    }

    [Fact]
    public void UixStaticText_StyleClassSetter_BlankOrNullIsLabel()
    {
        var label = Uninitialised<UixStaticText>();
        foreach (string? blank in new[] { null, "", "   ", "\t" })
        {
            label.StyleClass = blank!;
            Assert.Equal(UixFormStyles.LabelClass, label.StyleClass);
        }
        label.StyleClass = UixFormStyles.LabelMutedClass;
        Assert.Equal(UixFormStyles.LabelMutedClass, label.StyleClass);
        label.StyleClass = "betteruixtests.custom";
        Assert.Equal("betteruixtests.custom", label.StyleClass);
    }

    [Fact]
    public void ResolveNormal_UnknownOrNullClass_GivesLabelsColour_NeverThrows()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixColor sentinel = UixColor.FromBytes(1, 2, 3);
        UixColor label = UixStyleRegistry.Resolve(UixFormStyles.LabelClass, theme).Normal.TextColor;

        UixVisual unknown = UixStaticTextPainter.ResolveNormal("betteruixtests.no-such-class", theme, sentinel);
        UixVisual none = UixStaticTextPainter.ResolveNormal(null, theme, sentinel);
        UixVisual blank = UixStaticTextPainter.ResolveNormal("", theme, sentinel);

        Assert.Equal(label, unknown.TextColor);
        Assert.Equal(label, none.TextColor);
        Assert.Equal(label, blank.TextColor);
        Assert.NotEqual(sentinel, unknown.TextColor);
        // A known class resolves itself.
        Assert.Equal(UixStyleRegistry.Resolve(UixFormStyles.LabelMutedClass, theme).Normal,
            UixStaticTextPainter.ResolveNormal(UixFormStyles.LabelMutedClass, theme, sentinel));
    }

    [Fact]
    public void UixAdoptedStaticText_PressInside_IsNotHandled()
    {
        var source = Uninitialised<GuiElementStaticText>();
        source.Bounds = Calculated(10, 122, 90, 20);
        var adopted = new UixAdoptedStaticText(capi, source);
        adopted.Bounds.CalcWorldBounds();

        Assert.True(adopted.IsPositionInside(50, 130));
        var press = new MouseEvent(50, 130);
        adopted.OnMouseDown(capi, press);
        Assert.False(press.Handled);
    }

    // ---------- GuiComposer: the open stack and Gourmand's steps on real staticElements ----------

    [Fact]
    public void GuiComposer_StaticElements_IsADictionaryOfEveryElementByKey()
    {
        FieldInfo? field = typeof(GuiComposer).GetField("staticElements", Instance);
        Assert.NotNull(field);
        Assert.Equal(typeof(Dictionary<string, GuiElement>), field!.FieldType);
        Assert.False(field.IsPublic);

        GuiComposer composer = NewComposer(ElementBounds.Fixed(0, 0, 260, 378));
        var probe = new Probe(ElementBounds.Fixed(0, 0, 10, 10));
        composer.AddInteractiveElement(probe, "probe");
        var elements = (Dictionary<string, GuiElement>)field.GetValue(composer)!;
        Assert.Same(probe, elements["probe"]); // interactive elements are listed among the static elements too
        Assert.Same(probe, composer.GetElement("probe"));
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.5f)]
    [InlineData(2f)]
    [InlineData(3f)]
    public void GuiComposer_BuiltLikeTheDrawer_GourmandRowLandsInTheClippedContent_NothingElseMoves(float scale)
    {
        RuntimeEnv.GUIScale = scale;
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(250f, DefaultRows); // scrollable: with scrollbar
        Assert.True(g.IsScrollable);
        ElementBounds composerBounds = ElementBounds.Fixed(500, 100, g.Width, g.Height);
        composerBounds.ParentBounds = ElementBounds.Empty;
        GuiComposer composer = NewComposer(composerBounds);

        // UixCharacterStatsDrawer.Compose's order: follower, tab (offset bounds), card, scrollbar, clip end, clip, content, rows.
        var chrome = new List<GuiElement>
        {
            new Probe(ElementBounds.Fixed(0, 0, 0, 0)),
            new Probe(TabBounds(g)),
            new Probe(ElementBounds.Fixed(0, 0, g.Width, g.Height)),
            new Probe(UixFixedBounds.Of(g.Scrollbar)),
            new Probe(ElementBounds.Fixed(0, 0, 0, 0)),
        };
        foreach (GuiElement e in chrome)
        {
            composer.AddInteractiveElement(e);
        }
        ElementBounds viewport = UixFixedBounds.Of(g.Viewport);
        composer.BeginClip(viewport);
        ElementBounds content = ElementBounds.Fixed(0, 0, g.Viewport.Width, g.ContentHeight);
        composer.BeginChildElements(content);
        var rows = new List<(GuiElement Element, int Row)>();
        string[] barKeys = { "fruitBar", "vegetableBar", "grainBar", "proteinBar", "dairyBar" };
        string[] barLabels = { "Fruit", "Vegetable", "Grain", "Protein", "Dairy" };
        for (int i = 0; i < g.Rows.Count; i++)
        {
            UixStatsDrawerRow row = g.Rows[i];
            var label = Uninitialised<UixStaticText>();
            label.Bounds = UixFixedBounds.Of(UixCharacterStatsDrawerLayout.LabelBox(row));
            label.SetValue(row.Kind == UixStatsDrawerRowKind.Bar ? barLabels[i - 1] : $"row {i}");
            composer.AddInteractiveElement(label);
            rows.Add((label, i));
            if (row.Kind == UixStatsDrawerRowKind.Bar)
            {
                var bar = Uninitialised<UixStatbar>();
                bar.Bounds = UixFixedBounds.Of(row.Value);
                composer.AddInteractiveElement(bar, barKeys[i - 1]);
                rows.Add((bar, i));
            }
        }
        // Our compose leaves the stack open (no EndChildElements / EndClip). Bounds as Compose() leaves them: calculated.
        composerBounds.CalcWorldBounds();
        var elements = (Dictionary<string, GuiElement>)typeof(GuiComposer).GetField("staticElements", Instance)!.GetValue(composer)!;
        foreach (GuiElement e in elements.Values)
        {
            e.Bounds.CalcWorldBounds();
        }
        var before = new Dictionary<GuiElement, double>(ReferenceEqualityComparer.Instance);
        foreach (GuiElement e in elements.Values)
        {
            before[e] = e.Bounds.fixedY;
        }
        composer.Composed = true;

        // ---- Gourmand 1.9.7 PlayerStatsDialog.Compose ----
        ElementBounds secondToLastBar = composer.GetStatbar("proteinBar").Bounds;
        ElementBounds lastBar = composer.GetStatbar("dairyBar").Bounds;
        double barSpacingY = lastBar.fixedY - secondToLastBar.fixedY;
        GuiElementStaticText lastText = elements.Values.OfType<GuiElementStaticText>().First(s => s.Text == "Dairy");
        double onlyBelow = lastBar.fixedY + lastBar.OuterHeight;
        foreach (GuiElement element in elements.Values)
        {
            if (element.Bounds.fixedY > onlyBelow)
            {
                element.Bounds.fixedY += barSpacingY;
            }
        }
        composer.Composed = false;
        // AddStaticText / AddStatbar need native Cairo here: their elements are stood in for with the same bounds and add path.
        var newText = Uninitialised<GuiElementStaticText>();
        newText.Bounds = lastText.Bounds.BelowCopy();
        composer.AddStaticElement(newText);
        var newBar = new Probe(lastBar.CopyOffsetedSibling(0, barSpacingY));
        composer.AddInteractiveElement(newBar, "gourmandBar");

        // The new elements: in the content box (Gourmand's copies keep it, the open stack adds it too), inside the viewport clip.
        Assert.Equal(20.0, barSpacingY, 6);
        Assert.Same(content, newText.Bounds.ParentBounds);
        Assert.Same(content, newBar.Bounds.ParentBounds);
        Assert.Same(viewport, newText.InsideClipBounds);
        Assert.Same(viewport, newBar.InsideClipBounds);
        Assert.Equal(122.0, newText.Bounds.fixedY, 6);
        Assert.Equal(128.0, newBar.Bounds.fixedY, 6);

        // Only rows below the dairy bar moved, by 20; the chrome, the clip and the content box did not.
        foreach ((GuiElement e, int row) in rows)
        {
            Assert.Equal(before[e] + (row >= 6 ? 20.0 : 0.0), e.Bounds.fixedY, 6);
        }
        foreach (GuiElement e in elements.Values.Where(e => !rows.Any(r => ReferenceEquals(r.Element, e)) && !ReferenceEquals(e, newText)
            && !ReferenceEquals(e, newBar)))
        {
            Assert.True(before[e] == e.Bounds.fixedY, $"scale {scale}: {e.GetType().Name} at fixedY {before[e]} moved to {e.Bounds.fixedY}");
        }
        Assert.Contains(elements.Values, e => e.GetType().Name == "GuiElementClip" && ReferenceEquals(e.Bounds, viewport));
        Assert.Contains(elements.Values, e => ReferenceEquals(e.Bounds, content)); // BeginChildElements' GuiElementParent
    }

    // ---------- the built mod ----------

    [GameInstalledFact]
    public void DrawOrders_ClipEndAfterEveryDrawOrderZeroElement_TabAfterTheClipEnd()
    {
        ModUnderTest mod = Mod.Value;
        double clipEnd = (double)mod.Drawer.GetField("ClipEndDrawOrder", Static)!.GetRawConstantValue()!;
        double toggle = (double)mod.Drawer.GetField("ToggleDrawOrder", Static)!.GetRawConstantValue()!;

        Assert.Equal(0.3, clipEnd);
        Assert.Equal(0.4, toggle);
        // After vanilla's default (0: our rows and whatever a mod appends), before vanilla's drop-downs (0.5) and hover texts (0.9).
        Assert.InRange(clipEnd, 0.0 + 1e-9, 0.5 - 1e-9);
        Assert.True(toggle > clipEnd && toggle < 0.5);

        // The instances report them.
        var end = (GuiElement)Activator.CreateInstance(mod.Type("BetterUIX.Vanilla.StatsDrawerClipEnd"), Instance, null, new object[] { capi }, null)!;
        Assert.Equal(0.3, end.DrawOrder);
        var tab = (GuiElement)RuntimeHelpers.GetUninitializedObject(mod.Type("BetterUIX.Vanilla.UixDrawerToggle"));
        Assert.Equal(0.4, tab.DrawOrder);
        var follower = (GuiElement)RuntimeHelpers.GetUninitializedObject(mod.Type("BetterUIX.Vanilla.StatsDrawerFollower"));
        Assert.True(follower.DrawOrder < 0.0);
        Assert.Equal(0.0, Uninitialised<GuiElementStaticText>().DrawOrder);
    }

    [GameInstalledFact]
    public void ClipEnd_IsAZeroBox_NeverHitAndNeverHandlesPresses()
    {
        ModUnderTest mod = Mod.Value;
        var end = (GuiElement)Activator.CreateInstance(mod.Type("BetterUIX.Vanilla.StatsDrawerClipEnd"), Instance, null, new object[] { capi }, null)!;
        Assert.Equal(0.0, end.Bounds.fixedX);
        Assert.Equal(0.0, end.Bounds.fixedY);
        Assert.Equal(0.0, end.Bounds.fixedWidth);
        Assert.Equal(0.0, end.Bounds.fixedHeight);
        end.Bounds.ParentBounds = ElementBounds.Empty;
        end.Bounds.CalcWorldBounds();

        Assert.False(end.IsPositionInside(0, 0));
        var press = new MouseEvent(0, 0);
        end.OnMouseDown(capi, press);
        Assert.False(press.Handled);
    }

    [GameInstalledFact]
    public void TabBounds_PutTheVerticalPositionInTheFixedOffset()
    {
        ModUnderTest mod = Mod.Value;
        MethodInfo toggleBounds = mod.Drawer.GetMethod("ToggleBounds", Static)!;
        Assert.NotNull(toggleBounds);
        Type rectType = toggleBounds.GetParameters()[0].ParameterType;
        object rect = Activator.CreateInstance(rectType, 260f, 165f, 14f, 48f)!;

        var bounds = (ElementBounds)toggleBounds.Invoke(null, new[] { rect })!;

        Assert.Equal(260.0, bounds.fixedX);
        Assert.Equal(0.0, bounds.fixedY);
        Assert.Equal(165.0, bounds.fixedOffsetY);
        Assert.Equal(14.0, bounds.fixedWidth);
        Assert.Equal(48.0, bounds.fixedHeight);
    }

    [GameInstalledFact]
    public void MissingMember_RealCharacterExtraDialogs_1_22_7_HasEverythingTheDrawerReads()
    {
        ModUnderTest mod = Mod.Value;
        Type extra = mod.Context.LoadFromAssemblyName(new AssemblyName("VSEssentials"))
            .GetType("Vintagestory.GameContent.CharacterExtraDialogs", throwOnError: true)!;

        object? missing = mod.Drawer.GetMethod("MissingMember", Static)!.Invoke(null, new object[] { extra });

        Assert.Null(missing);
        // The field the drawer (and Gourmand) read every element through.
        var elementsField = (FieldInfo?)mod.Drawer.GetField("ElementsField", Static)!.GetValue(null);
        Assert.NotNull(elementsField);
        Assert.Equal(typeof(Dictionary<string, GuiElement>), elementsField!.FieldType);
        Assert.Equal(typeof(GuiComposer), elementsField.DeclaringType);

        // The three members the review added: the interactive elements, the draw order (rebuilt only by Compose()) and the clip
        // element's push / pop flag (counted for StatsDrawerClipEnd.PopCount).
        var interactive = (FieldInfo?)mod.Drawer.GetField("InteractiveField", Static)!.GetValue(null);
        Assert.NotNull(interactive);
        Assert.Equal("interactiveElements", interactive!.Name);
        Assert.Equal(typeof(GuiComposer), interactive.DeclaringType);
        Assert.Equal(typeof(Dictionary<string, GuiElement>), interactive.FieldType);

        var drawOrder = (FieldInfo?)mod.Drawer.GetField("DrawOrderField", Static)!.GetValue(null);
        Assert.NotNull(drawOrder);
        Assert.Equal("interactiveElementsInDrawOrder", drawOrder!.Name);
        Assert.Equal(typeof(GuiComposer), drawOrder.DeclaringType);
        Assert.Equal(typeof(List<GuiElement>), drawOrder.FieldType);

        var clipType = (Type?)mod.Drawer.GetField("ClipType", Static)!.GetValue(null);
        Assert.NotNull(clipType);
        Assert.Equal("Vintagestory.API.Client.GuiElementClip", clipType!.FullName);
        Assert.Same(typeof(GuiElement).Assembly, clipType.Assembly);
        var clipFlag = (FieldInfo?)mod.Drawer.GetField("ClipFlagField", Static)!.GetValue(null);
        Assert.NotNull(clipFlag);
        Assert.Equal("clip", clipFlag!.Name);
        Assert.Equal(typeof(bool), clipFlag.FieldType);
        // The flag is what BeginClip / EndClip pass: true pushes, false pops.
        object push = Activator.CreateInstance(clipType, Instance, null, new object[] { capi, true, ElementBounds.Fixed(0, 0, 1, 1) }, null)!;
        object pop = Activator.CreateInstance(clipType, Instance, null, new object[] { capi, false, ElementBounds.Fixed(0, 0, 1, 1) }, null)!;
        Assert.Equal(true, clipFlag.GetValue(push));
        Assert.Equal(false, clipFlag.GetValue(pop));
    }

    [GameInstalledFact]
    public void ClipEnd_PopCount_DefaultsTo1_AndPopsThatManyScissors()
    {
        ModUnderTest mod = Mod.Value;
        var counter = new ScissorCounter();
        ICoreClientAPI api = ScissorCounter.Api(counter);
        var end = (GuiElement)Activator.CreateInstance(mod.Type("BetterUIX.Vanilla.StatsDrawerClipEnd"), Instance, null, new object[] { api }, null)!;
        PropertyInfo popCount = end.GetType().GetProperty("PopCount")!;

        Assert.Equal(1, popCount.GetValue(end));
        end.RenderInteractiveElements(0f);
        Assert.Equal(1, counter.Pops);

        foreach (int n in new[] { 0, 2, 3 })
        {
            counter.Pops = 0;
            popCount.SetValue(end, n);
            end.RenderInteractiveElements(0f);
            Assert.Equal(n, counter.Pops);
        }
        Assert.Equal(0, counter.Pushes);
    }

    [GameInstalledFact]
    public void NoCompatHookSource_IsRegistered_TheDrawerDoesNotYieldToComposeExtraGuisHandlers()
    {
        ModUnderTest mod = Mod.Value;
        List<(MethodBase Caller, MethodBase Callee)> calls = mod.AllCalls();

        // The scan sees calls: Apply registers the ComposeStatsGui compat target.
        Assert.Contains(calls, c => c.Caller.DeclaringType?.FullName == "BetterUIX.Vanilla.CharacterStatsDrawerPatch" && c.Caller.Name == "Apply"
            && c.Callee.DeclaringType?.FullName == "BetterUIX.Vanilla.VanillaUiHost" && c.Callee.Name == "AddCompatTargets");

        // Nobody calls the host's hook source registration (ReplaceCharacterStatsPanel included); the compat layer's AddHookSource
        // is reached only through that wrapper.
        Assert.DoesNotContain(calls, c => c.Callee.DeclaringType?.FullName == "BetterUIX.Vanilla.VanillaUiHost" && c.Callee.Name == "AddCompatHookSource");
        Assert.All(calls.Where(c => c.Callee.DeclaringType?.FullName == "BetterUIX.Vanilla.VanillaCompat" && c.Callee.Name == "AddHookSource"),
            c => Assert.Equal("BetterUIX.Vanilla.VanillaUiHost.AddCompatHookSource", c.Caller.DeclaringType!.FullName + "." + c.Caller.Name));
    }

    // ---------- helpers ----------

    private const UixStatsDrawerRowKind H = UixStatsDrawerRowKind.Header;
    private const UixStatsDrawerRowKind B = UixStatsDrawerRowKind.Bar;
    private const UixStatsDrawerRowKind V = UixStatsDrawerRowKind.Value;

    private static readonly UixStatsDrawerRowKind[] DefaultRows =
        new[] { H }.Concat(Enumerable.Repeat(B, 5)).Concat(new[] { H }).Concat(Enumerable.Repeat(V, 8)).ToArray();

    /// <summary>The tab's bounds as <c>UixCharacterStatsDrawer.ToggleBounds</c> makes them (checked against the mod above).</summary>
    private static ElementBounds TabBounds(UixCharacterStatsDrawerGeometry g)
    {
        ElementBounds b = UixFixedBounds.Of(g.Toggle);
        b.fixedOffsetY = b.fixedY;
        b.fixedY = 0;
        return b;
    }

    private GuiComposer NewComposer(ElementBounds bounds)
        => (GuiComposer)Activator.CreateInstance(typeof(GuiComposer), Instance, null, new object[] { capi, bounds, "playerstats" }, null)!;

    /// <summary>Methods a method body calls / constructs / loads (call, callvirt, newobj, ldftn).</summary>
    private static List<MethodBase> Calls(MethodBase method) => ModUnderTest.CallsOf(method);

    /// <summary>A plain element (no textures, no Cairo) standing in for the drawer's chrome.</summary>
    private sealed class Probe : GuiElement
    {
        public Probe(ElementBounds bounds) : base(null!, bounds)
        {
        }
    }

    /// <summary>Counts <c>Render.PushScissor</c> / <c>PopScissor</c> calls.</summary>
    private sealed class ScissorCounter
    {
        public int Pops { get; set; }
        public int Pushes { get; set; }

        /// <summary>A client API whose interface getters return counting fakes (everything else default).</summary>
        public static ICoreClientAPI Api(ScissorCounter counter)
        {
            ICoreClientAPI api = DispatchProxy.Create<ICoreClientAPI, CountingProxy>();
            ((CountingProxy)(object)api).Counter = counter;
            return api;
        }
    }

    public class CountingProxy : DispatchProxy
    {
        internal object Counter { get; set; } = null!;

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod is null)
            {
                return null;
            }
            var counter = (ScissorCounter)Counter;
            switch (targetMethod.Name)
            {
                case "PopScissor":
                    counter.Pops++;
                    return null;
                case "PushScissor":
                    counter.Pushes++;
                    return null;
            }
            Type type = targetMethod.ReturnType;
            if (type.IsInterface && targetMethod.Name.StartsWith("get_", StringComparison.Ordinal))
            {
                object proxy = DispatchProxy.Create(type, typeof(CountingProxy));
                ((CountingProxy)proxy).Counter = Counter;
                return proxy;
            }
            return type == typeof(void) || !type.IsValueType ? null : Activator.CreateInstance(type);
        }
    }

    /// <summary>The built mod in its own load context.</summary>
    private sealed class ModUnderTest
    {
        public MainMenuApiGuardTests.GameLoadContext Context { get; }
        public Assembly Assembly { get; }
        public Type Drawer { get; }

        public ModUnderTest()
        {
            Context = new MainMenuApiGuardTests.GameLoadContext(MainMenuApiGuardTests.GameDir);
            Context.LoadFromAssemblyPath(MainMenuApiGuardTests.GameLibPath);
            Assembly = Context.LoadFromAssemblyPath(MainMenuApiGuardTests.FindModAssembly());
            Drawer = Type("BetterUIX.Vanilla.UixCharacterStatsDrawer");
        }

        public Type Type(string name) => Assembly.GetType(name, throwOnError: true)!;

        /// <summary>Every (caller, callee) pair in the mod's method bodies.</summary>
        public List<(MethodBase Caller, MethodBase Callee)> AllCalls()
        {
            Type[] types;
            try
            {
                types = Assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types.OfType<Type>().ToArray();
            }
            var result = new List<(MethodBase, MethodBase)>();
            foreach (Type t in types)
            {
                foreach (MethodBase m in t.GetMethods(Instance | Static | BindingFlags.DeclaredOnly).Cast<MethodBase>()
                    .Concat(t.GetConstructors(Instance | Static | BindingFlags.DeclaredOnly)))
                {
                    foreach (MethodBase callee in CallsOf(m))
                    {
                        result.Add((m, callee));
                    }
                }
            }
            return result;
        }

        public static List<MethodBase> CallsOf(MethodBase method)
        {
            var found = new List<MethodBase>();
            byte[]? il;
            try
            {
                il = method.GetMethodBody()?.GetILAsByteArray();
            }
            catch (Exception)
            {
                return found;
            }
            if (il is null)
            {
                return found;
            }
            Type[]? typeArgs = method.DeclaringType is { IsGenericType: true } dt ? dt.GetGenericArguments() : null;
            Type[]? methodArgs = method is MethodInfo { IsGenericMethod: true } mi ? mi.GetGenericArguments() : null;
            // call 0x28, callvirt 0x6F, newobj 0x73, ldftn 0xFE 0x06 - each followed by a 4-byte token. Every offset is tried: a false
            // positive just fails to resolve (or resolves to an unrelated method, harmless for "contains" / "does not contain" checks
            // on specific names).
            for (int i = 0; i + 4 < il.Length; i++)
            {
                int tokenAt;
                if (il[i] is 0x28 or 0x6F or 0x73)
                {
                    tokenAt = i + 1;
                }
                else if (il[i] == 0xFE && il[i + 1] == 0x06 && i + 5 < il.Length)
                {
                    tokenAt = i + 2;
                }
                else
                {
                    continue;
                }
                int token = BitConverter.ToInt32(il, tokenAt);
                if ((token >> 24) is not (0x06 or 0x0A or 0x2B))
                {
                    continue; // MethodDef, MemberRef, MethodSpec only
                }
                try
                {
                    if (method.Module.ResolveMethod(token, typeArgs, methodArgs) is { } callee)
                    {
                        found.Add(callee);
                    }
                }
                catch (Exception)
                {
                }
            }
            return found;
        }
    }
}
