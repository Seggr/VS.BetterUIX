using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Tests.Theme;
using BetterUIX.Tests.Vanilla.CrashRepro;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Xunit;
using Fake = BetterUIX.Tests.Vanilla.BetterModsRestyleGameTests.Fake;
using Path = System.IO.Path;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The mod side of the restyle of BetterMods' three big windows in a world, against the installed game and without BetterMods: redrawing
/// a texture with and without Komet, taking a failed look back and composing the open window again, another theme while a window is open,
/// the first frame of a new mod cell, and which control subclasses count as vanilla.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class BetterModsIngameRestyleTests
{
    private const BindingFlags Static = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    private const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private const string BrowserName = "BetterMods browser dialog";
    private const string PopupsName = "BetterMods profiles dialog menus";
    private const string TitleKey = "title";

    private static Type Mod(string name) => CrashReproHost.ModType(name);

    private static Type Ingame => Mod("BetterUIX.Vanilla.BetterModsIngame");

    private static Type Restyle => Mod("BetterUIX.Vanilla.LegacyRestyle");

    private static object? Call(Type type, string method, params object?[] args)
        => CrashReproHost.Invoke(type.GetMethod(method, Static) ?? throw new MissingMethodException(type.Name, method), null, args);

    /// <summary>Private statics of the mod, set for one test.</summary>
    private sealed class Statics : IDisposable
    {
        private readonly List<(FieldInfo Field, object? Before)> saved = new();

        public void Set(Type type, string name, object? value)
        {
            FieldInfo field = type.GetField(name, Static) ?? throw new MissingFieldException(type.Name, name);
            saved.Add((field, field.GetValue(null)));
            field.SetValue(null, value);
        }

        public void Dispose()
        {
            foreach ((FieldInfo field, object? before) in Enumerable.Reverse(saved))
            {
                field.SetValue(null, before);
            }
        }
    }

    /// <summary>Harmony's by-reference access to a field, as the mod makes it.</summary>
    private static object FieldRef(Type declaring, Type instance, string field)
    {
        FieldInfo target = declaring.GetField(field, Instance) ?? throw new MissingFieldException(declaring.Name, field);
        return CrashReproHost.GameType("0Harmony", "HarmonyLib.AccessTools").GetMethods(Static)
            .Single(m => m.Name == "FieldRefAccess" && m.GetGenericArguments().Length == 2
                && m.GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { typeof(FieldInfo) }))
            .MakeGenericMethod(instance, target.FieldType).Invoke(null, new object[] { target })!;
    }

    private static object ThemeOf(string preset)
    {
        object definition = Call(Mod(typeof(UixThemePresets).FullName!), "Get", preset)!;
        return definition.GetType().GetProperty("Theme")!.GetValue(definition)!;
    }

    // ---------- redrawing a texture ----------

    private sealed class Log : LoggerBase
    {
        public List<(EnumLogType Type, string Text)> Entries { get; } = new();

        protected override void LogImpl(EnumLogType logType, string format, params object[] args)
            => Entries.Add((logType, args is { Length: > 0 } ? string.Format(format, args) : format));
    }

    /// <summary>Textures as the game and a GL driver handle them: the same size is updated in place, and a freed id is handed out again.</summary>
    private sealed class Textures
    {
        private readonly SortedSet<int> free = new(Enumerable.Range(1, 50));

        public List<string> Calls { get; } = new();

        public int Live => 50 - free.Count;

        public object? Answer(string method, object?[] args)
        {
            switch (method)
            {
                case "LoadOrUpdateCairoTexture":
                    var surface = (ImageSurface)args[0]!;
                    var texture = (LoadedTexture)args[2]!;
                    if (texture.TextureId != 0 && texture.Width == surface.Width && texture.Height == surface.Height)
                    {
                        Calls.Add($"update {texture.TextureId}");
                        break;
                    }
                    if (texture.TextureId != 0)
                    {
                        Delete(texture.TextureId);
                    }
                    texture.TextureId = free.Min;
                    free.Remove(texture.TextureId);
                    (texture.Width, texture.Height) = (surface.Width, surface.Height);
                    Calls.Add($"new {texture.TextureId}");
                    break;
                case "DeleteTexture":
                    Delete((int)args[0]!);
                    break;
            }
            return null;
        }

        private void Delete(int id)
        {
            Assert.True(free.Add(id), $"texture {id} is deleted twice");
            Calls.Add($"delete {id}");
        }
    }

    /// <summary>
    /// Without Komet a texture of the same size is updated in place, as the game does it. With Komet, which does not show such an update, it
    /// gets a new id: made before the old one is deleted (else the driver hands out the same id), in the same object.
    /// </summary>
    [GameInstalledTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Upload_RedrawsATexture(bool komet)
    {
        CrashReproHost.EnsureNativeCairo();
        Type compat = Mod("BetterUIX.Compat.ModCompat");
        MethodInfo upload = Mod("BetterUIX.Compat.TextureUpload").GetMethod("Upload", Static)!;
        var log = new Log();
        var textures = new Textures();
        IModLoader loader = Fake.Create<IModLoader>((name, args) => name == "IsModEnabled" ? komet && (string)args[0]! == "komet" : null);
        IGuiAPI gui = Fake.Create<IGuiAPI>(textures.Answer);
        ICoreClientAPI capi = Fake.Create<ICoreClientAPI>((name, _) => name switch { "get_ModLoader" => loader, "get_Gui" => gui, _ => (object?)null });
        var texture = new LoadedTexture(null) { IgnoreUndisposed = true };
        void Upload(int width, int height)
        {
            using var surface = new ImageSurface(Format.Argb32, width, height);
            object?[] args = { capi, surface, texture };
            CrashReproHost.Invoke(upload, null, args);
            Assert.Same(texture, args[2]);
            Assert.Equal((width, height), (texture.Width, texture.Height));
            Assert.Equal(1, textures.Live);
        }
        try
        {
            Call(compat, "Init", capi, log);
            Upload(20, 10);
            Assert.Equal("new 1", Assert.Single(textures.Calls));
            Assert.Empty(log.Entries); // nothing was worked around yet
            textures.Calls.Clear();

            Upload(20, 10);
            Assert.Equal(komet ? new[] { "new 2", "delete 1" } : new[] { "update 1" }, textures.Calls);
            Assert.Equal(komet ? 2 : 1, texture.TextureId);
            textures.Calls.Clear();

            Upload(30, 10);
            Assert.Equal(komet ? new[] { "new 1", "delete 2" } : new[] { "delete 1", "new 1" }, textures.Calls);

            // One message pair for all uses in ten minutes.
            Assert.Equal(komet ? new[] { EnumLogType.Notification, EnumLogType.Error } : Array.Empty<EnumLogType>(), log.Entries.Select(e => e.Type));
            Assert.All(log.Entries, e => Assert.Contains("komet", e.Text, StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            texture.TextureId = 0;
            Call(compat, "Init", null, null);
        }
    }

    /// <summary>An upload into a texture that already has a picture goes through <c>TextureUpload</c>, else Komet keeps the old one on screen.</summary>
    [Fact]
    public void RedrawnTextures_AreNotUploadedDirectly()
    {
        string mod = Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "BetterUIX");
        string[] files = Directory.GetFiles(Path.Combine(mod, "Vanilla", "BetterModsIngame"), "*.cs")
            .Append(Path.Combine(mod, "Vanilla", "LegacyTextButtonPatch.cs"))
            .Append(Path.Combine(mod, "Showcase", "Views", "ShowcaseLegacyElements.cs"))
            .ToArray();
        Assert.True(files.Length >= 8, $"only {files.Length} files found");
        string[] direct = files.SelectMany(f => File.ReadLines(f).Select((line, i) => (File: Path.GetFileName(f), Number: i + 1, Code: line.Split("//")[0])))
            .Where(l => Regex.IsMatch(l.Code, @"\b(LoadOrUpdateCairoTexture|LoadCairoTexture|generateTexture)\s*\("))
            .Select(l => $"{l.File}:{l.Number}: {l.Code.Trim()}").ToArray();
        Assert.True(direct.Length == 0, string.Join(Environment.NewLine, direct));
        Assert.Contains(files, f => File.ReadAllText(f).Contains("TextureUpload.Upload(", StringComparison.Ordinal));
    }

    // ---------- an open window ----------

    /// <summary>A static element of the window; <c>GuiComposer.Compose</c> calls <see cref="BeforeCalcBounds"/> first, which is where the patch runs.</summary>
    private sealed class ComposePrefix : GuiElement
    {
        public ComposePrefix(ICoreClientAPI capi) : base(capi, Bounds(0))
        {
        }

        public Action? Prefix { get; set; }

        public int Composes { get; private set; }

        public override void BeforeCalcBounds() => Prefix?.Invoke();

        public override void ComposeElements(Context ctxStatic, ImageSurface surface) => Composes++;
    }

    /// <summary>Tells the fallback that a window is one of BetterMods': its type's assembly stands in for that mod.</summary>
    private sealed class ModElement : GuiElement
    {
        public ModElement(ICoreClientAPI capi) : base(capi, Bounds(40))
        {
        }

        public override void ComposeElements(Context ctxStatic, ImageSurface surface)
        {
        }
    }

    private sealed class Window : GuiDialog
    {
        public Window(ICoreClientAPI capi) : base(capi)
        {
        }

        public override string ToggleKeyCombinationCode => "";
    }

    /// <summary>A fake of the game with some answers of its own.</summary>
    public class Overlay : DispatchProxy
    {
        private ICoreClientAPI inner = null!;
        private Dictionary<string, object> answers = null!;

        public static ICoreClientAPI Create(ICoreClientAPI inner, Dictionary<string, object> answers)
        {
            ICoreClientAPI proxy = Create<ICoreClientAPI, Overlay>();
            ((Overlay)(object)proxy).inner = inner;
            ((Overlay)(object)proxy).answers = answers;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
            => answers.TryGetValue(targetMethod!.Name, out object? answer) ? answer : targetMethod.Invoke(inner, args);
    }

    private static ElementBounds Bounds(double y) => ElementBounds.Fixed(0, y, 200, 20);

    /// <summary>The mod browser of BetterMods as far as its restyle needs it, open in a session whose main-thread tasks wait in a list.</summary>
    private sealed class OpenBrowser : IDisposable
    {
        private readonly Statics statics = new();
        private readonly ModSession session;
        private readonly List<Action> tasks = new();

        public OpenBrowser()
        {
            CrashReproHost.EnsureNativeCairo();
            Game = new FakeGame(realComposerManager: true);
            session = new ModSession(Game, 1f);
            var open = new List<object>();
            IClientEventAPI events = Fake.Create<IClientEventAPI>((name, args) =>
            {
                if (name == "EnqueueMainThreadTask")
                {
                    tasks.Add((Action)args[0]!);
                }
                return null;
            });
            ICoreClientAPI capi = Overlay.Create(Game.Api, new Dictionary<string, object> { ["get_Event"] = events, ["get_OpenedGuis"] = open });
            Type host = session.Host.GetType();
            CrashReproHost.SetStaticProperty(host, "Current", CrashReproHost.Invoke(host.GetConstructors(Instance).Single(c => c.GetParameters().Length == 3), null,
                new[] { capi, Game.Logger, host.GetProperty("Config")!.GetValue(session.Host) }));

            foreach (string field in new[] { "staticElements", "interactiveElements" })
            {
                statics.Set(Ingame, field, FieldRef(typeof(GuiComposer), typeof(GuiComposer), field));
            }
            statics.Set(Ingame, "browserComposer", "test-browser");
            statics.Set(Ingame, "browserTitleKey", TitleKey);
            statics.Set(Ingame, "browserStatusKey", null);
            statics.Set(Ingame, "installKey", "install");
            statics.Set(Ingame, "rowType", typeof(Window)); // no row in this one
            statics.Set(Ingame, "bettermods", typeof(ModElement).Assembly);

            ElementBounds bounds = ElementBounds.Fixed(0, 0, 300, 100);
            Status = new GuiElementStaticText(Game.Api, "Queued", EnumTextOrientation.Left, Bounds(20), CairoFont.WhiteDetailText().WithColor(GuiStyle.WarningTextColor));
            Font = Status.Font;
            Probe = new ComposePrefix(Game.Api);
            Composer = Game.Api.Gui.CreateCompo("test-browser", bounds)
                .AddStaticElement(Probe, "probe")
                .AddStaticElement(new GuiElementInset(Game.Api, Bounds(60), 3, 0.8f), "inset") // what a theme change looks for
                .AddStaticElement(Status, TitleKey)
                .AddInteractiveElement(new ModElement(Game.Api), "element");
            Probe.Prefix = () => Call(Ingame, "BrowserComposePrefix", Composer);
            var window = new Window(Game.Api);
            window.Composers["main"] = Composer;
            open.Add(window);
            Composer.Compose();
        }

        public FakeGame Game { get; }

        public GuiComposer Composer { get; }

        public ComposePrefix Probe { get; }

        public GuiElementStaticText Status { get; }

        /// <summary>BetterMods' own font of <see cref="Status"/>.</summary>
        public CairoFont Font { get; }

        public void SetTheme(string preset) => session.Runtime.GetType().GetMethod("SetTheme")!.Invoke(session.Runtime, new[] { ThemeOf(preset) });

        /// <summary>The next main-thread tick; how many tasks it had.</summary>
        public int Tick()
        {
            Action[] now = tasks.ToArray();
            tasks.Clear();
            foreach (Action task in now)
            {
                task();
            }
            return now.Length;
        }

        public void Dispose()
        {
            try
            {
                Composer?.Dispose();
            }
            finally
            {
                statics.Dispose();
                session.Dispose();
            }
        }
    }

    private static double[] Warning(string preset) => UixBetterModsStyles.ToneColor(UixThemePresets.Get(preset).Theme, UixBetterModsTone.Warning).ToDoubles();

    /// <summary>A failed restyle: logged once, and on the next tick the open window is composed again in BetterMods' own look, for good.</summary>
    [GameInstalledFact]
    public void Fail_TakesTheLookBack_AndComposesTheOpenWindowAgain()
    {
        using var browser = new OpenBrowser();
        Assert.Equal(1, browser.Probe.Composes);
        Assert.NotSame(browser.Font, browser.Status.Font);
        Assert.Empty(browser.Game.Ledger.Errors);

        Call(Ingame, "Fail", BrowserName, new InvalidOperationException("a bake"));
        Assert.Equal(1, browser.Probe.Composes); // not inside the render that failed
        Assert.Contains(BrowserName, Assert.Single(browser.Game.Ledger.Errors));

        Assert.Equal(1, browser.Tick());
        Assert.Equal(2, browser.Probe.Composes);
        Assert.Same(browser.Font, browser.Status.Font);
        Assert.Equal(GuiStyle.WarningTextColor, browser.Font.Color);

        browser.Composer.ReCompose();
        Assert.Same(browser.Font, browser.Status.Font);
        Call(Ingame, "Fail", BrowserName, new InvalidOperationException("again"));
        Assert.Single(browser.Game.Ledger.Errors);
        Assert.Empty(browser.Game.Ledger.Findings);
    }

    /// <summary>
    /// Another theme while the window is open: composed again on the next tick, in the new colours. What a text says is read from BetterMods'
    /// font, not from the one the restyle gave it.
    /// </summary>
    [GameInstalledFact]
    public void AnotherTheme_ColoursAnOpenWindowAgain()
    {
        using var browser = new OpenBrowser();
        string[] presets = UixThemePresets.Ids.GroupBy(id => string.Join(",", Warning(id))).Select(g => g.First()).Take(3).ToArray();
        Assert.True(presets.Length > 1);
        int composes = 1;
        foreach (string preset in presets)
        {
            browser.SetTheme(preset);
            Assert.Equal(1, browser.Tick());
            Assert.Equal(++composes, browser.Probe.Composes);
            Assert.Equal(Warning(preset), browser.Status.Font.Color);
        }
        Assert.Equal(GuiStyle.WarningTextColor, browser.Font.Color);
        Assert.Empty(browser.Game.Ledger.Errors);
        Assert.Empty(browser.Game.Ledger.Findings);
    }

    // ---------- tabs of the classic window ----------

    private sealed class Tabs : GuiElement
    {
        public int composedActiveIndex = 2;
        public int composedHoverIndex = 1;
        public string text = "";

        public Tabs(ICoreClientAPI capi) : base(capi, Bounds(0))
        {
        }
    }

    /// <summary>BetterMods bakes the viewed and the hovered tab again only after another tab was it, unless its two indices say "none".</summary>
    [GameInstalledFact]
    public void Tabs_AreBakedAgain_AlsoWithoutTheOptionalFields()
    {
        using var statics = new Statics();
        statics.Set(Ingame, "bettermods", null);
        string type = typeof(Tabs).FullName!;
        object? Optional(string name) => Call(Ingame, "OptionalInt", type, name);
        Assert.Null(Optional("gone"));
        Assert.Null(Optional(nameof(Tabs.text))); // another type than expected

        var tabs = new Tabs(FakeClientApi.Create());
        statics.Set(Ingame, "bakedActiveTab", null);
        statics.Set(Ingame, "bakedHoveredTab", null);
        Call(Ingame, "BakeTabsAgain", tabs);
        Assert.Equal((2, 1), (tabs.composedActiveIndex, tabs.composedHoverIndex));

        statics.Set(Ingame, "bakedActiveTab", Optional(UixBetterModsIngameContract.BakedActiveTab));
        statics.Set(Ingame, "bakedHoveredTab", Optional(UixBetterModsIngameContract.BakedHoveredTab));
        Call(Ingame, "BakeTabsAgain", tabs);
        Assert.Equal((-1, -1), (tabs.composedActiveIndex, tabs.composedHoverIndex));
    }

    /// <summary>Both when the window is decorated (another theme) and when that is taken back (a failed restyle).</summary>
    [Fact]
    public void Tabs_AreBakedAgain_WhenDecoratedAndWhenTakenBack()
    {
        string code = File.ReadAllText(Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "BetterUIX", "Vanilla", "BetterModsIngame",
            "BetterModsIngame.Profiles.cs"));
        Assert.Matches(@"if \(!chipsNarrow\)\s*\{\s*BakeTabsAgain\(profiles!\);\s*undo\.Add\(\(\) => BakeTabsAgain\(profiles!\)\);\s*\}", code);
    }

    // ---------- open popups ----------

    private sealed class Panel : GuiElement
    {
        public Panel(ICoreClientAPI capi) : base(capi, Bounds(0))
        {
        }

        public bool IsOpen { get; set; }

        public int Bakes { get; private set; }

        public void Compose() => Bakes++;
    }

    /// <summary>BetterMods bakes the rename panel only when it opens; a recompose of the window bakes it again while it is open.</summary>
    [GameInstalledFact]
    public void OpenPanel_IsBakedAgain_WithItsWindow()
    {
        var game = new FakeGame(realComposerManager: true);
        using var session = new ModSession(game, 1f);
        using var statics = new Statics();
        statics.Set(Ingame, "interactiveElements", FieldRef(typeof(GuiComposer), typeof(GuiComposer), "interactiveElements"));
        statics.Set(Ingame, "profilesComposer", "test-profiles");
        statics.Set(Ingame, "panelType", typeof(Panel));
        statics.Set(Ingame, "panelOpen", typeof(Panel).GetProperty(nameof(Panel.IsOpen))!.GetMethod);
        statics.Set(Ingame, "panelBake", typeof(Panel).GetMethod(nameof(Panel.Compose)));
        var panel = new Panel(game.Api);
        GuiComposer Composer(string name) => game.Api.Gui.CreateCompo(name, ElementBounds.Fixed(0, 0, 300, 100)).AddInteractiveElement(panel, "panel");
        using GuiComposer composer = Composer("test-profiles"), other = Composer("test-other");

        Call(Ingame, "PopupsComposedPostfix", composer);
        Assert.Equal(0, panel.Bakes);
        panel.IsOpen = true;
        Call(Ingame, "PopupsComposedPostfix", other);
        Assert.Equal(0, panel.Bakes);
        Call(Ingame, "PopupsComposedPostfix", composer);
        Assert.Equal(1, panel.Bakes);

        // Also after a failure: then these are BetterMods' bakes without ours.
        Call(Restyle, "Fail", PopupsName, new InvalidOperationException("a bake"));
        Call(Ingame, "PopupsComposedPostfix", composer);
        Assert.Equal(2, panel.Bakes);
    }

    // ---------- first frame of a new mod cell ----------

    /// <summary>Stands in for the game's compose of a cell with the restyle's postfix on it.</summary>
    private sealed class CellComposer
    {
        private readonly Action compose;

        public CellComposer(Action compose) => this.compose = compose;

        public int Calls { get; private set; }

        public void Compose(object cell)
        {
            Calls++;
            compose();
        }
    }

    /// <summary>
    /// The game composes a cell only inside its first render, after the restyle's prefix. A cell without a texture is composed before it, so
    /// that its first frame has the surface, wells and frames too; a cell that has one is left alone.
    /// </summary>
    [GameInstalledTheory]
    [InlineData("BetterUIX.Vanilla.BetterModsIngame", "CellLook")]
    [InlineData("BetterUIX.Vanilla.MainMenu.ModsScreen.ModsCardPatch", "CellPaint")]
    public void NewCell_IsComposedBeforeItsFirstFrame(string patch, string state)
    {
        Type type = Mod(patch), cellType = CrashReproHost.GameType("VintagestoryLib", "Vintagestory.Client.NoObf.GuiElementModCell");
        object cell = RuntimeHelpers.GetUninitializedObject(cellType);
        var texture = new LoadedTexture(null) { IgnoreUndisposed = true };
        CrashReproHost.SetField(cell, "modcellTexture", texture);
        object look = Activator.CreateInstance(type.GetNestedType(state, BindingFlags.NonPublic)!, nonPublic: true)!;
        using var statics = new Statics();
        statics.Set(type, "cellTexture", FieldRef(cellType, cellType, "modcellTexture"));
        CellComposer Composer(Action compose)
        {
            var composer = new CellComposer(compose);
            statics.Set(type, "composeCell", Delegate.CreateDelegate(typeof(Action<>).MakeGenericType(cellType), composer, nameof(CellComposer.Compose)));
            return composer;
        }
        bool First() => (bool)Call(type, "ComposeFirst", cell, look)!;
        void Paint(bool painted) => CrashReproHost.SetField(look, "Painted", painted);

        CellComposer own = Composer(() => Paint(true));
        Assert.True(First());
        Assert.Equal(1, own.Calls);

        Paint(false); // the restyle left this one to BetterMods or the game
        CellComposer plain = Composer(() => { });
        Assert.False(First());
        Assert.Equal(1, plain.Calls);

        Composer(() => throw new InvalidOperationException("a compose"));
        Assert.False(First());

        CellComposer again = Composer(() => Paint(true));
        texture.TextureId = 7;
        Assert.False(First());
        Assert.Equal(0, again.Calls);
        texture.TextureId = 0;
    }

    /// <summary>The method the first frame composes with.</summary>
    [GameInstalledFact]
    public void ModCell_HasACompose()
        => Assert.Equal(typeof(void), CrashReproHost.GameType("VintagestoryLib", "Vintagestory.Client.NoObf.GuiElementModCell")
            .GetMethod("Compose", Instance | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null)?.ReturnType);

    /// <summary>The filter makes all cells anew on each letter: the hover of a new one starts at its end, later it moves.</summary>
    [GameInstalledFact]
    public void Hover_OfANewCell_DoesNotFadeIn()
    {
        object look = Activator.CreateInstance(Ingame.GetNestedType("CellLook", BindingFlags.NonPublic)!, nonPublic: true)!;
        object hover = look.GetType().GetProperty("Hover")!.GetValue(look)!;
        object theme = ThemeOf(UixThemePresets.Ids.First());
        float Animate(bool on, float dt, bool shown) => (float)Call(Ingame, "Animate", hover, on, theme, dt, shown)!;
        Assert.Equal(1f, Animate(true, 0.016f, shown: false));
        Assert.Equal(0f, Animate(false, 0.016f, shown: false));
        Assert.Equal(1f, Animate(true, 0.016f, shown: false));
        Assert.True(Animate(false, 0.001f, shown: true) > 0.5f);
        Assert.Equal(0f, Animate(false, 10f, shown: true));
        Assert.True(Animate(true, 0.001f, shown: true) < 0.5f);
    }

    // ---------- subclasses of vanilla's controls ----------

    private class Wrapper : GuiElementSwitch
    {
        public Wrapper(ICoreClientAPI capi) : base(capi, null, Bounds(0))
        {
        }

        public override void ComposeElements(Context ctx, ImageSurface surface) => base.ComposeElements(ctx, surface);
    }

    private sealed class WrapperOfAWrapper : Wrapper
    {
        public WrapperOfAWrapper(ICoreClientAPI capi) : base(capi)
        {
        }
    }

    private sealed class OtherDrawing : GuiElementSwitch
    {
        public OtherDrawing(ICoreClientAPI capi) : base(capi, null, Bounds(0))
        {
        }

        public override void ComposeElements(Context ctx, ImageSurface surface)
        {
        }
    }

    private sealed class SameDrawing : GuiElementSwitch
    {
        public SameDrawing(ICoreClientAPI capi) : base(capi, null, Bounds(0))
        {
        }
    }

    private static readonly Type[] VanillaTypes = { typeof(GuiElementSwitch) };

    private static readonly (string, Type[])[] DrawMethods = { ("ComposeElements", new[] { typeof(Context), typeof(ImageSurface) }) };

    /// <summary>A type a mod's restyle vouched for is drawn like the control it wraps; no other subclass with its own drawing is, for one session.</summary>
    [GameInstalledFact]
    public void AcceptWrapper_CountsForThatTypeOnly()
    {
        bool Vanilla(Type type) => (bool)Call(Restyle, "DrawsLikeVanilla", type, VanillaTypes, DrawMethods)!;
        void Others()
        {
            Assert.True(Vanilla(typeof(GuiElementSwitch)));
            Assert.True(Vanilla(typeof(SameDrawing)));
            Assert.False(Vanilla(typeof(OtherDrawing)));
            Assert.False(Vanilla(typeof(WrapperOfAWrapper)));
        }
        Call(Restyle, "Reset");
        try
        {
            Others();
            Assert.False(Vanilla(typeof(Wrapper)));

            Call(Restyle, "AcceptWrapper", typeof(Wrapper)); // also when it was asked for before
            Assert.True(Vanilla(typeof(Wrapper)));
            Others();
        }
        finally
        {
            Call(Restyle, "Reset");
        }
        Assert.False(Vanilla(typeof(Wrapper)));
        Call(Restyle, "Reset");
    }
}
