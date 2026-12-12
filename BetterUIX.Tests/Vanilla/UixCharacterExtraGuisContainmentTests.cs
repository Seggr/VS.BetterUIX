using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The Gourmand 1.9.7 crash fix, run against the BUILT mod (<c>BetterUIX.dll</c>, loaded with the game's VintagestoryLib / 0Harmony /
/// VSEssentials in a private <see cref="MainMenuApiGuardTests.GameLoadContext"/>; the test host does not reference the mod, its types
/// are internal): <c>UixCharacterWindow.AfterCompose</c> raises <c>GuiDialogCharacter.ComposeExtraGuis</c> one handler at a time and
/// contains EVERY failure (vanilla / foreign: one Warning per handler per session plus the stats fallback when the drawer is in use;
/// own: one Error, no fallback), always drops the environment placeholder, and classifies handlers by method and target assembly
/// (own only for the running BetterUIX build's identity). The session gates are cleared by <c>Reset</c> (called from
/// <c>VanillaUiHost.Dispose</c>).
/// <para>
/// "Drawer in use" (<c>CharacterStatsDrawerPatch.ConvertsFor</c> true) is reached by wiring the mod's statics by reflection: a
/// <c>VanillaUiHost</c> built through its private constructor (default config, no compat features → no yield), a placeholder
/// <c>UixRuntime.Current</c>, the drawer marked applied, an uninitialised vanilla <c>CharacterExtraDialogs</c> returned by the fake
/// <c>ModLoader.GetModSystem</c> whose <c>dlg</c> is the dialog, and a <c>"playercharacter"</c> composer holding a <c>UixTabs</c>.
/// Every test resets all of it first.
/// </para>
/// <para>
/// Since TODO-0370 the drawer honours the vanilla <c>"playerstats"</c> contract: foreign <c>ComposeExtraGuis</c> handlers are no yield
/// reason any more (the drawer's subscriber hook source and its yield Notification were removed), and <c>AfterCompose</c> ends with
/// <c>UixCharacterStatsDrawer.AfterExtraGuis</c>, which measures what the handlers added to the drawer's content box. Its measuring,
/// relayout decision (pending / composing gates, the relayout-still-needs-a-scrollbar fallback), clip balance (<c>PopCount</c>),
/// static-element fallback, compose trigger and session state are tested here on a hand-made, composed drawer state (probe elements in
/// the composer's static / interactive / draw-order lists, a real <c>StatsDrawerClipEnd</c>, no Cairo), and the queued tasks are run by
/// hand through <c>RecomposeContained</c>. Composing itself (adopting foreign static texts, or an element missing from the draw
/// order) needs native Cairo: only the attempt is observed.
/// </para>
/// Not covered: a throwing <c>Describe</c> (every step that can throw on a real delegate is already guarded inside it, so no real
/// delegate reaches <c>SafeDescribe</c>'s catch) and the queued recomposes themselves (need a running client). Skipped when the game
/// is not installed.
/// </summary>
public sealed class UixCharacterExtraGuisContainmentTests
{
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private const string FallbackTask = "betteruix-character-stats-fallback";
    private const string RelayoutTask = "betteruix-character-stats-relayout";
    private const string Precaution = "As a precaution, the character window's stats panel is switched to the vanilla window";

    /// <summary>The mod loaded once for this class (its statics are reset before every test).</summary>
    private static readonly Lazy<ModUnderTest> Mod = new(() => new ModUnderTest());

    private readonly ModUnderTest mod;
    private readonly Recorder recorder = new();
    private readonly ICoreClientAPI capi;
    private readonly object dialog;
    private readonly List<string> calls = new();

    public UixCharacterExtraGuisContainmentTests()
    {
        mod = Mod.Value;
        mod.ResetAll();
        capi = RecordingApi.Create(recorder);
        dialog = mod.NewDialog();
    }

    private Module VanillaModule => typeof(GuiDialog).Assembly.ManifestModule;

    private Module OwnModule => mod.Assembly.ManifestModule;

    // ---------- containment: foreign ----------

    [GameInstalledFact]
    public void ThrowingForeignHandler_IsContained_LaterHandlersStillRun()
    {
        Subscribe(() => calls.Add("first"), ForeignThrow("gourmand boom"), () => calls.Add("last"));

        AfterCompose();

        Assert.Equal(new[] { "first", "last" }, calls);
        string warning = Assert.Single(recorder.Warnings);
        Assert.StartsWith("[BetterUIX] The GuiDialogCharacter.ComposeExtraGuis handler of 'BetterUIX.Tests' (", warning);
        Assert.Contains(nameof(UixCharacterExtraGuisContainmentTests), warning);
        Assert.Contains("System.InvalidOperationException: gourmand boom", warning);
        Assert.Empty(recorder.Errors);
        // No drawer in use (no host): no fallback sentence, nothing queued.
        Assert.DoesNotContain(Precaution, warning);
        Assert.Empty(recorder.Enqueued);
        Assert.False(mod.StatsFallbackQueued);
        Assert.False(mod.DrawerFailed);
    }

    [GameInstalledFact]
    public void SeveralThrowingForeignHandlers_AreAllContained_EachWarnedOnce()
    {
        Subscribe(ForeignThrow("one"), () => calls.Add("between"), ForeignThrow2("two"));

        AfterCompose();
        AfterCompose();

        Assert.Equal(new[] { "between", "between" }, calls);
        Assert.Equal(2, recorder.Warnings.Count);
        Assert.Contains(recorder.Warnings, w => w.Contains("InvalidOperationException: one"));
        Assert.Contains(recorder.Warnings, w => w.Contains("NotSupportedException: two"));
    }

    [GameInstalledFact]
    public void SameThrowingHandler_IsWarnedOncePerSession_AgainAfterReset()
    {
        Subscribe(ForeignThrow("again"));

        AfterCompose();
        AfterCompose();
        AfterCompose();
        Assert.Single(recorder.Warnings);

        mod.ResetWindow();
        AfterCompose();
        Assert.Equal(2, recorder.Warnings.Count);
    }

    // ---------- containment: vanilla ----------

    [GameInstalledFact]
    public void ThrowingVanillaAssemblyHandler_IsContained_WarnedOnce_LaterHandlersRun()
    {
        Subscribe(() => calls.Add("before"), Thrower(VanillaModule, "vanilla boom"), () => calls.Add("after"));

        AfterCompose();
        AfterCompose();

        Assert.Equal(new[] { "before", "after", "before", "after" }, calls);
        string warning = Assert.Single(recorder.Warnings);
        Assert.Contains("handler of 'VintagestoryAPI'", warning);
        Assert.Contains("System.InvalidOperationException: vanilla boom", warning);
        Assert.Empty(recorder.Errors);
        Assert.Empty(recorder.Enqueued);
    }

    [GameInstalledFact]
    public void VanillaAssemblyHandler_RunsInOrder_WhenItDoesNotThrow()
    {
        Subscribe(() => calls.Add("a"), Nop(VanillaModule), () => calls.Add("b"));
        AfterCompose();
        Assert.Equal(new[] { "a", "b" }, calls);
        Assert.Empty(recorder.Warnings);
    }

    [GameInstalledFact]
    public void NoSubscribers_IsANoOp()
    {
        AfterCompose();
        Assert.Empty(recorder.Warnings);
        Assert.Empty(recorder.Errors);
        Assert.Empty(recorder.Enqueued);
    }

    // ---------- containment: own ----------

    [GameInstalledFact]
    public void ThrowingOwnAssemblyHandler_LogsAnErrorOnce_NotAWarning()
    {
        Subscribe(Thrower(OwnModule, "own boom"), () => calls.Add("after"));

        AfterCompose();
        AfterCompose();

        Assert.Equal(new[] { "after", "after" }, calls);
        string error = Assert.Single(recorder.Errors);
        Assert.Contains("handler of 'BetterUIX'", error);
        Assert.Contains("own boom", error);
        Assert.DoesNotContain(Precaution, error);
        Assert.Empty(recorder.Warnings);
    }

    [GameInstalledFact]
    public void ThrowingOwnAssemblyHandler_DrawerInUse_NoFallback()
    {
        mod.PutDrawerInUse(dialog, capi, recorder);
        Assert.True(mod.ConvertsFor(dialog));
        Subscribe(Thrower(OwnModule, "own boom"));

        AfterCompose();

        Assert.Single(recorder.Errors);
        Assert.DoesNotContain(Precaution, recorder.Errors[0]);
        Assert.Empty(recorder.Enqueued);
        Assert.False(mod.StatsFallbackQueued);
        Assert.False(mod.DrawerFailed);
        Assert.True(mod.ConvertsFor(dialog));
    }

    // ---------- stats fallback (drawer in use) ----------

    [GameInstalledFact]
    public void DrawerInUse_Wiring_ConvertsForIsTrue_AndFalseOnceFailed()
    {
        Assert.False(mod.ConvertsFor(dialog));
        mod.PutDrawerInUse(dialog, capi, recorder);
        Assert.True(mod.ConvertsFor(dialog));
        Assert.False(mod.ConvertsFor(mod.NewDialog()));
        mod.FailDrawerForSession();
        Assert.False(mod.ConvertsFor(dialog));
    }

    [GameInstalledFact]
    public void ThrowingVanillaHandler_DrawerInUse_QueuesTheFallbackOnce_AndFailsTheDrawer()
    {
        mod.PutDrawerInUse(dialog, capi, recorder);
        Subscribe(Thrower(VanillaModule, "vanilla boom"), () => calls.Add("after"));

        AfterCompose();

        Assert.Equal(new[] { "after" }, calls);
        Assert.Equal(new[] { FallbackTask }, recorder.Enqueued);
        Assert.True(mod.StatsFallbackQueued);
        Assert.True(mod.DrawerFailed);
        Assert.False(mod.ConvertsFor(dialog));
        string warning = Assert.Single(recorder.Warnings);
        Assert.Contains("vanilla boom", warning);
        Assert.EndsWith(Precaution + " for this session (the window is recomposed once).", warning);
    }

    [GameInstalledFact]
    public void ThrowingForeignHandler_DrawerInUse_QueuesTheFallback()
    {
        mod.PutDrawerInUse(dialog, capi, recorder);
        Subscribe(ForeignThrow("gourmand boom"));

        AfterCompose();

        Assert.Equal(new[] { FallbackTask }, recorder.Enqueued);
        Assert.True(mod.StatsFallbackQueued);
        Assert.True(mod.DrawerFailed);
        Assert.Contains(Precaution, Assert.Single(recorder.Warnings));
    }

    [GameInstalledFact]
    public void Fallback_IsQueuedAtMostOncePerSession_AgainAfterReset()
    {
        mod.PutDrawerInUse(dialog, capi, recorder);
        Subscribe(ForeignThrow("one"), ForeignThrow2("two"));

        AfterCompose();
        Assert.Single(recorder.Enqueued);
        Assert.Equal(2, recorder.Warnings.Count);
        Assert.Contains(Precaution, recorder.Warnings[0]);
        Assert.DoesNotContain(Precaution, recorder.Warnings[1]);

        // The queued gate alone holds, even if the drawer were usable again.
        mod.SetDrawerFailed(false);
        Assert.True(mod.ConvertsFor(dialog));
        Subscribe(Thrower(VanillaModule, "three"));
        AfterCompose();
        Assert.Single(recorder.Enqueued);
        Assert.DoesNotContain(Precaution, recorder.Warnings.Last());

        mod.ResetWindow();
        AfterCompose();
        Assert.Equal(2, recorder.Enqueued.Count);
    }

    [GameInstalledFact]
    public void FallbackAlreadyQueued_ThrowingHandler_QueuesNothingMore()
    {
        mod.PutDrawerInUse(dialog, capi, recorder);
        mod.StatsFallbackQueued = true;
        Subscribe(ForeignThrow("late"));

        AfterCompose();

        Assert.Empty(recorder.Enqueued);
        Assert.DoesNotContain(Precaution, Assert.Single(recorder.Warnings));
        Assert.True(mod.StatsFallbackQueued);
        Assert.False(mod.DrawerFailed);
    }

    [GameInstalledFact]
    public void ThrowingEnqueue_LeavesTheStateUntouched_WarnsOnce()
    {
        mod.PutDrawerInUse(dialog, capi, recorder);
        recorder.ThrowOnEnqueue = true;
        Subscribe(ForeignThrow("gourmand boom"), () => calls.Add("after"));

        AfterCompose();
        AfterCompose();

        Assert.Equal(new[] { "after", "after" }, calls);
        Assert.Equal(2, recorder.EnqueueAttempts);
        Assert.Empty(recorder.Enqueued);
        Assert.False(mod.StatsFallbackQueued);
        Assert.False(mod.DrawerFailed);
        Assert.True(mod.ConvertsFor(dialog));
        Assert.Equal(2, recorder.Warnings.Count);
        Assert.Single(recorder.Warnings, w => w.StartsWith("[BetterUIX] Character window: switching the stats panel to vanilla failed: "));
        string failure = Assert.Single(recorder.Warnings, w => w.Contains("gourmand boom"));
        Assert.DoesNotContain(Precaution, failure);

        // Once the enqueue works again the fallback still happens.
        recorder.ThrowOnEnqueue = false;
        mod.ResetWindow();
        AfterCompose();
        Assert.Equal(new[] { FallbackTask }, recorder.Enqueued);
        Assert.True(mod.StatsFallbackQueued);
        Assert.True(mod.DrawerFailed);
    }

    // ---------- reading the raw handler list ----------

    [GameInstalledFact]
    public void ReadingTheHandlerListFails_WarnsOnce_RunsNothing()
    {
        // A null dialog makes the backing-field read throw (TargetException).
        mod.AfterCompose(null, capi);
        mod.AfterCompose(null, capi);

        string warning = Assert.Single(recorder.Warnings);
        Assert.StartsWith("[BetterUIX] Character window: reading the ComposeExtraGuis handlers failed; none ran: ", warning);
        Assert.Empty(recorder.Enqueued);

        mod.ResetWindow();
        mod.AfterCompose(null, capi);
        Assert.Equal(2, recorder.Warnings.Count);
    }

    // ---------- environment placeholder ----------

    [GameInstalledFact]
    public void Placeholder_IsRemoved_WhenAForeignHandlerThrows()
    {
        object placeholder = mod.InstallPlaceholder(dialog, capi);
        Subscribe(ForeignThrow("x"));

        AfterCompose();

        Assert.Null(mod.Placeholder);
        Assert.Null(mod.EnvironmentComposer(dialog));
        Assert.NotNull(placeholder);
    }

    [GameInstalledFact]
    public void Placeholder_IsRemoved_WhenAVanillaHandlerThrows()
    {
        mod.InstallPlaceholder(dialog, capi);
        Subscribe(Thrower(VanillaModule, "vanilla boom"));

        AfterCompose();

        Assert.Null(mod.Placeholder);
        Assert.Null(mod.EnvironmentComposer(dialog));
        Assert.Single(recorder.Warnings);
    }

    // ---------- subscriber listing and origin ----------

    [GameInstalledFact]
    public void ExtraGuiSubscribers_ListsEveryHandlerInOrder_WithAssemblyHandlerNameAndOrigin()
    {
        Subscribe(() => calls.Add("x"), Nop(VanillaModule), Nop(OwnModule));

        IList list = mod.ExtraGuiSubscribers(dialog, capi);

        Assert.Equal(3, list.Count);
        Described first = mod.Describe(list[0]!);
        Assert.Equal("BetterUIX.Tests", first.Assembly);
        Assert.Null(first.Owner);
        Assert.StartsWith(typeof(UixCharacterExtraGuisContainmentTests).FullName!, first.Handler);
        Assert.Equal("BetterUIX.Tests", first.Display);
        Assert.Equal("Foreign", first.Origin);
        Assert.Equal(("VintagestoryAPI", "Vanilla"), (mod.Describe(list[1]!).Assembly, mod.Describe(list[1]!).Origin));
        Assert.Equal(("BetterUIX", "Own"), (mod.Describe(list[2]!).Assembly, mod.Describe(list[2]!).Origin));
    }

    [GameInstalledFact]
    public void Origin_CombinesMethodAndTargetAssemblies()
    {
        object ownTarget = mod.NewOwnObject();
        Subscribe(
            Bound(VanillaModule, this),          // vanilla method, foreign target
            Bound(VanillaModule, new Vec3d()),   // vanilla method, vanilla target
            Bound(VanillaModule, ownTarget),     // vanilla method, own target
            Bound(OwnModule, this),              // own method, foreign target
            Bound(OwnModule, new Vec3d()),       // own method, vanilla target
            Bound(OwnModule, ownTarget));        // own method, own target

        string[] origins = mod.ExtraGuiSubscribers(dialog, capi).Cast<object>().Select(e => mod.Describe(e).Origin).ToArray();

        Assert.Equal(new[] { "Foreign", "Vanilla", "Own", "Foreign", "Own", "Own" }, origins);
    }

    [GameInstalledFact]
    public void VanillaMethodWithForeignTarget_IsContainedAsForeign()
    {
        mod.PutDrawerInUse(dialog, capi, recorder);
        Subscribe(BoundThrower(VanillaModule, this, "bound boom"));

        AfterCompose();

        string warning = Assert.Single(recorder.Warnings);
        Assert.Contains("bound boom", warning);
        Assert.Empty(recorder.Errors);
        Assert.Single(recorder.Enqueued);
    }

    [GameInstalledFact]
    public void AssemblyNamedLikeBetterUix_ButAnotherBuild_IsForeign()
    {
        // The test host's own BetterUIX.Controls.dll: an own NAME, but not the running mod build (other identity).
        Module lookalike = typeof(BetterUIX.Controls.Vanilla.UixEventSubscribers).Assembly.ManifestModule;
        Assert.Equal("BetterUIX.Controls", lookalike.Assembly.GetName().Name);
        Subscribe(Nop(lookalike), Thrower(lookalike, "fork boom"));

        Assert.All(mod.ExtraGuiSubscribers(dialog, capi).Cast<object>(), e => Assert.Equal("Foreign", mod.Describe(e).Origin));
        AfterCompose();
        Assert.Contains("fork boom", Assert.Single(recorder.Warnings));
        Assert.Empty(recorder.Errors);
    }

    [GameInstalledFact]
    public void ExtraGuiSubscribers_None_IsEmpty()
    {
        Assert.Empty(mod.ExtraGuiSubscribers(dialog, capi));
    }

    // ---------- mod id lookup ----------

    [GameInstalledFact]
    public void ModIdLookup_IsCachedAfterSuccess()
    {
        Subscribe(() => calls.Add("x"));
        mod.ExtraGuiSubscribers(dialog, capi);
        mod.ExtraGuiSubscribers(dialog, capi);
        AfterCompose();
        Assert.Equal(1, recorder.ModsCalls);
    }

    [GameInstalledFact]
    public void ModIdLookup_IsRetriedAfterAnException_ThenCached()
    {
        recorder.ThrowOnMods = true;
        Subscribe(() => calls.Add("x"));

        Assert.Null(mod.Describe(mod.ExtraGuiSubscribers(dialog, capi)[0]!).Owner);
        mod.ExtraGuiSubscribers(dialog, capi);
        Assert.Equal(2, recorder.ModsCalls);

        recorder.ThrowOnMods = false;
        mod.ExtraGuiSubscribers(dialog, capi);
        mod.ExtraGuiSubscribers(dialog, capi);
        Assert.Equal(3, recorder.ModsCalls);

        mod.ResetWindow();
        mod.ExtraGuiSubscribers(dialog, capi);
        Assert.Equal(4, recorder.ModsCalls);
    }

    // ---------- session gates ----------

    [GameInstalledFact]
    public void WindowReset_ClearsFallbackGate()
    {
        mod.StatsFallbackQueued = true;
        mod.ResetWindow();
        Assert.False(mod.StatsFallbackQueued);
    }

    [GameInstalledFact]
    public void DrawerReset_ClearsTheDrawerSessionState()
    {
        mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        mod.ForeignExtra = 20f;
        mod.RelayoutPending = true;
        mod.RelayoutComposing = true;
        mod.ScrollValue = 42f;
        Assert.NotNull(mod.CurrentDrawer);

        mod.ResetDrawer();

        Assert.Null(mod.CurrentDrawer);
        Assert.Equal(0f, mod.ForeignExtra);
        Assert.False(mod.RelayoutPending);
        Assert.False(mod.RelayoutComposing);
        Assert.Equal(0f, mod.ScrollValue);
    }

    [GameInstalledFact]
    public void DrawerReset_ReportsTheStaticElementFallbackAgain()
    {
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        d.AddForeignElement(new Probe(ElementBounds.Fixed(0, 0, 10, 10)), "static");
        mod.AfterExtraGuis(dialog, capi);
        Assert.Single(recorder.Warnings);

        mod.ResetDrawer();
        DrawerProbe again = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        again.AddForeignElement(new Probe(ElementBounds.Fixed(0, 0, 10, 10)), "static");
        mod.AfterExtraGuis(dialog, capi);
        Assert.Equal(2, recorder.Warnings.Count);
    }

    [GameInstalledFact]
    public void Scroll_IsClampedRememberedAndMovesTheContent()
    {
        // Window 250: viewport 230, rows 314 -> range 0..84.
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 250f, expanded: true, isRelayout: false);

        mod.Scroll(50f);
        Assert.Equal(50f, mod.ScrollValue);
        Assert.Equal(-50.0, d.Content.fixedY);

        mod.Scroll(500f);
        Assert.Equal(84f, mod.ScrollValue);
        Assert.Equal(-84.0, d.Content.fixedY);

        mod.Scroll(-5f);
        Assert.Equal(0f, mod.ScrollValue);
        Assert.Equal(0.0, d.Content.fixedY);
    }

    [GameInstalledFact]
    public void DrawerFailForSession_ForgetsTheComposedDrawer()
    {
        mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        mod.FailDrawerForSession();
        Assert.Null(mod.CurrentDrawer);
        Assert.True(mod.DrawerFailed);
    }

    // ---------- no yield on ComposeExtraGuis handlers (TODO-0370) ----------

    [GameInstalledFact]
    public void ForeignExtraGuisHandler_IsNoYieldReason_TheDrawerStaysInUse()
    {
        // Before TODO-0370 a foreign handler made the drawer yield (hook source + Notification); now it runs against the drawer.
        mod.PutDrawerInUse(dialog, capi, recorder);
        Subscribe(() => calls.Add("gourmand"), Nop(VanillaModule));

        Assert.True(mod.ConvertsFor(dialog));
        AfterCompose();

        Assert.Equal(new[] { "gourmand" }, calls);
        Assert.True(mod.ConvertsFor(dialog));
        Assert.Empty(recorder.Warnings);
        Assert.Empty(recorder.Errors);
        Assert.Empty(recorder.Others);
        Assert.Empty(recorder.Enqueued);
        Assert.False(mod.DrawerFailed);
    }

    // ---------- AfterExtraGuis: what the handlers added to the drawer ----------

    [GameInstalledFact]
    public void AfterExtraGuis_GourmandRow_ExtraHeight20_ContentGrows_NoRelayout()
    {
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        // Gourmand: rows below the dairy bar shifted down 20, a label at the Dairy label's BelowCopy and a bar 20 below the dairy bar.
        d.ShiftOwnRowsFrom(6, 20);
        d.AddForeign(0, 122, 90, 20);
        d.AddForeign(98, 128, 142, 8);

        mod.AfterExtraGuis(dialog, capi);

        Assert.Equal(20f, mod.ForeignExtra);
        Assert.Equal(334f, d.ContentHeight);
        Assert.Equal(334.0, d.Content.fixedHeight);
        Assert.Empty(recorder.Enqueued);
        Assert.False(mod.RelayoutPending);
        Assert.Empty(recorder.Errors);
        Assert.Empty(recorder.Warnings);
        Assert.True(d.Composer.Composed); // everything drawn already: no recompose
        Assert.Equal(1, d.PopCount);
    }

    [GameInstalledFact]
    public void AfterExtraGuis_NothingAdded_NothingChanges()
    {
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);

        mod.AfterExtraGuis(dialog, capi);

        Assert.Equal(0f, mod.ForeignExtra);
        Assert.Equal(314f, d.ContentHeight);
        Assert.Equal(314.0, d.Content.fixedHeight);
        Assert.Empty(recorder.Enqueued);
        Assert.Empty(recorder.Warnings);
        Assert.Empty(recorder.Errors);
        Assert.True(d.Composer.Composed);
        Assert.Equal(1, d.PopCount);
        Assert.False(mod.RelayoutPending);
    }

    [GameInstalledFact]
    public void AfterExtraGuis_ForeignElementOutsideTheContentBox_IsNotMeasured()
    {
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        d.AddForeign(0, 400, 50, 50, inContent: false);

        mod.AfterExtraGuis(dialog, capi);

        Assert.Equal(0f, mod.ForeignExtra);
        Assert.Equal(314.0, d.Content.fixedHeight);
    }

    [GameInstalledFact]
    public void AfterExtraGuis_ScrollbarMustAppear_QueuesOneRelayout_ContentUntouched()
    {
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        d.AddForeign(0, 314, 240, 45); // 359 > viewport 358

        mod.AfterExtraGuis(dialog, capi);

        Assert.Equal(45f, mod.ForeignExtra); // read by the queued compose
        Assert.True(mod.RelayoutPending);
        Assert.False(mod.RelayoutComposing); // only while the queued task's recompose runs
        Assert.Equal(new[] { RelayoutTask }, recorder.Enqueued);
        Assert.Equal(314f, d.ContentHeight);
        Assert.Equal(314.0, d.Content.fixedHeight);
    }

    [GameInstalledFact]
    public void AfterExtraGuis_RelayoutPending_QueuesNoSecondOne()
    {
        mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false).AddForeign(0, 314, 240, 45);
        mod.AfterExtraGuis(dialog, capi);
        // A compose before the task ran (e.g. a theme change) needs the relayout again.
        mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false).AddForeign(0, 314, 240, 45);
        mod.AfterExtraGuis(dialog, capi);

        Assert.Equal(new[] { RelayoutTask }, recorder.Enqueued);
        Assert.True(mod.RelayoutPending);
    }

    [GameInstalledFact]
    public void RelayoutTask_OnAClosedDialog_ClearsPending_AndLaterComposesAreNotTheRelayout()
    {
        mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false).AddForeign(0, 314, 240, 45);
        mod.AfterExtraGuis(dialog, capi);
        Assert.True(mod.RelayoutPending);

        recorder.Tasks.Single()(); // the dialog is not open: Recompose does nothing

        Assert.False(mod.RelayoutPending);
        Assert.False(mod.RelayoutComposing); // so the next ordinary compose is no relayout
        Assert.Empty(recorder.Errors);
        Assert.Empty(recorder.Warnings);

        // A later need queues a new one (the gate is open again).
        mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false).AddForeign(0, 314, 240, 45);
        mod.AfterExtraGuis(dialog, capi);
        Assert.Equal(new[] { RelayoutTask, RelayoutTask }, recorder.Enqueued);
    }

    [GameInstalledFact]
    public void RelayoutTask_RecomposeThrows_IsContained_ErrorOnce_FlagsCleared()
    {
        mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false).AddForeign(0, 314, 240, 45);
        mod.AfterExtraGuis(dialog, capi);
        // Open: Recompose runs vanilla's ComposeGuis on the hand-made (uninitialised) dialog, which throws.
        mod.SetOpened(dialog, true);

        recorder.Tasks.Single()();

        string error = Assert.Single(recorder.Errors);
        Assert.StartsWith("[BetterUIX] Character window: recomposing for the stats drawer relayout failed: ", error);
        Assert.False(mod.RelayoutPending);
        Assert.False(mod.RelayoutComposing);

        // The same reason is logged once per session.
        mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false).AddForeign(0, 314, 240, 45);
        mod.AfterExtraGuis(dialog, capi);
        recorder.Tasks.Last()();
        Assert.Single(recorder.Errors);
    }

    [GameInstalledFact]
    public void RecomposeContained_LogsAnErrorOncePerReason_AndSwallows()
    {
        // A null dialog makes Recompose throw (IsOpened on null).
        mod.RecomposeContained(null, capi, "stats drawer toggle");
        mod.RecomposeContained(null, capi, "stats drawer toggle");
        mod.RecomposeContained(null, capi, "stats panel fallback");

        Assert.Equal(2, recorder.Errors.Count);
        Assert.StartsWith("[BetterUIX] Character window: recomposing for the stats drawer toggle failed: System.NullReferenceException", recorder.Errors[0]);
        Assert.StartsWith("[BetterUIX] Character window: recomposing for the stats panel fallback failed: ", recorder.Errors[1]);

        mod.ResetWindow();
        mod.RecomposeContained(null, capi, "stats drawer toggle");
        Assert.Equal(3, recorder.Errors.Count);
    }

    [GameInstalledFact]
    public void RecomposeContained_ClosedDialog_DoesNothing()
    {
        mod.RecomposeContained(dialog, capi, "stats drawer toggle");
        Assert.Empty(recorder.Errors);
    }

    [GameInstalledFact]
    public void FallbackTask_UsesRecomposeContained()
    {
        mod.PutDrawerInUse(dialog, capi, recorder);
        Subscribe(ForeignThrow("boom"));
        AfterCompose();
        Assert.Equal(new[] { FallbackTask }, recorder.Enqueued);
        mod.SetOpened(dialog, true);

        recorder.Tasks.Single()(); // throws inside: contained

        Assert.Contains(recorder.Errors, e => e.StartsWith("[BetterUIX] Character window: recomposing for the stats panel fallback failed: ", StringComparison.Ordinal));
    }

    [GameInstalledFact]
    public void AfterExtraGuis_FillingTheViewportExactly_NoRelayout()
    {
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        d.AddForeign(0, 314, 240, 44); // 358 = viewport

        mod.AfterExtraGuis(dialog, capi);

        Assert.Empty(recorder.Enqueued);
        Assert.Equal(358.0, d.Content.fixedHeight);
    }

    [GameInstalledFact]
    public void AfterExtraGuis_RelayoutStillNeedingAScrollbar_WarnsOnce_AndFallsBack()
    {
        // The relayout composed without a scrollbar, but the mod's rows grew again (they change on every compose).
        mod.PutDrawerInUse(dialog, capi, recorder);
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: true);
        d.AddForeign(0, 314, 240, 45);

        mod.AfterExtraGuis(dialog, capi);

        string warning = Assert.Single(recorder.Warnings);
        Assert.Equal(MismatchWarning + " Using the vanilla stats window for this session.", warning);
        Assert.Equal(new[] { FallbackTask }, recorder.Enqueued); // never a second relayout
        Assert.False(mod.RelayoutPending);
        Assert.True(mod.DrawerFailed);
        Assert.Equal(314.0, d.Content.fixedHeight); // rows are never clipped away silently: nothing applied

        // Warned once per session.
        mod.SetDrawerFailed(false);
        mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: true).AddForeign(0, 314, 240, 45);
        mod.AfterExtraGuis(dialog, capi);
        Assert.Single(recorder.Warnings);
    }

    [GameInstalledFact]
    public void AfterExtraGuis_RelayoutStillNeedingAScrollbar_DrawerNotInUse_WarnsWithoutFallback()
    {
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: true);
        d.AddForeign(0, 314, 240, 45);

        mod.AfterExtraGuis(dialog, capi);

        // No fallback queued (the drawer no longer converts): the Warning claims none.
        Assert.Equal(MismatchWarning, Assert.Single(recorder.Warnings));
        Assert.Empty(recorder.Enqueued);
        Assert.False(mod.StatsFallbackQueued);
        Assert.False(mod.DrawerFailed);
        Assert.Equal(314.0, d.Content.fixedHeight);
    }

    [GameInstalledFact]
    public void AfterExtraGuis_RelayoutStillNeedingAScrollbar_FallbackAlreadyQueued_NoSentence_NothingEnqueued()
    {
        mod.PutDrawerInUse(dialog, capi, recorder);
        mod.StatsFallbackQueued = true; // e.g. a handler failed earlier in this session
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: true);
        d.AddForeign(0, 314, 240, 45);

        mod.AfterExtraGuis(dialog, capi);

        Assert.Equal(MismatchWarning, Assert.Single(recorder.Warnings));
        Assert.Empty(recorder.Enqueued);
        Assert.False(mod.RelayoutPending);
        Assert.False(mod.DrawerFailed);
    }

    [GameInstalledFact]
    public void AfterExtraGuis_RelayoutWhoseScrollbarMayGo_AppliesTheHeight_NoFallback()
    {
        // The relayout kept a scrollbar the content no longer needs: harmless, the range just shrinks.
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: true, extra: 60f);

        mod.AfterExtraGuis(dialog, capi);

        Assert.Empty(recorder.Enqueued);
        Assert.Empty(recorder.Warnings);
        Assert.Equal(0f, mod.ForeignExtra);
        Assert.Equal(314.0, d.Content.fixedHeight);
    }

    // ---------- AfterExtraGuis: clip balance (StatsDrawerClipEnd.PopCount) ----------

    [GameInstalledFact]
    public void PopCount_StrayEndClip_Is0()
    {
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        d.AddForeignElement(mod.NewClip(capi, push: false)); // EndClip: already popped our scissor

        mod.AfterExtraGuis(dialog, capi);

        Assert.Equal(0, d.PopCount);
        Assert.Empty(recorder.Warnings);
    }

    [GameInstalledFact]
    public void PopCount_ClipLeftOpen_Is2()
    {
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        d.AddForeignElement(mod.NewClip(capi, push: true)); // BeginClip without EndClip

        mod.AfterExtraGuis(dialog, capi);

        Assert.Equal(2, d.PopCount);
    }

    [GameInstalledFact]
    public void PopCount_BalancedForeignClip_Is1_AndNeverNegative()
    {
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        d.AddForeignElement(mod.NewClip(capi, push: true));
        d.AddForeignElement(mod.NewClip(capi, push: false));
        mod.AfterExtraGuis(dialog, capi);
        Assert.Equal(1, d.PopCount);

        DrawerProbe two = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        two.AddForeignElement(mod.NewClip(capi, push: false));
        two.AddForeignElement(mod.NewClip(capi, push: false));
        mod.AfterExtraGuis(dialog, capi);
        Assert.Equal(0, two.PopCount);
    }

    // ---------- AfterExtraGuis: foreign elements the drawer cannot show / must compose ----------

    [GameInstalledFact]
    public void StaticOnlyForeignElement_WarnsOncePerOwnerAndType_AndFallsBack()
    {
        mod.PutDrawerInUse(dialog, capi, recorder);
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        d.AddForeignElement(new Probe(ElementBounds.Fixed(0, 0, 10, 10)), "static");
        d.AddForeignElement(new Probe(ElementBounds.Fixed(0, 0, 10, 10)), "static"); // same owner and type: one Warning
        d.AddForeign(0, 314, 240, 45); // would need a relayout, but the fallback comes first

        mod.AfterExtraGuis(dialog, capi);

        string warning = Assert.Single(recorder.Warnings);
        Assert.Equal(StaticWarning(typeof(Probe)) + " The stats panel uses the vanilla window for this session.", warning);
        Assert.Equal(new[] { FallbackTask }, recorder.Enqueued);
        Assert.True(mod.DrawerFailed);
        Assert.False(mod.RelayoutPending);
        Assert.Equal(0f, mod.ForeignExtra); // fallback queued: nothing measured
        Assert.Equal(1, d.PopCount);

        // Another type of the same owner: its own Warning (no fallback this time: one is queued already); the same type again: none.
        mod.SetDrawerFailed(false);
        DrawerProbe again = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        again.AddForeignElement(new Probe(ElementBounds.Fixed(0, 0, 10, 10)), "static");
        again.AddForeignElement(new OtherProbe(ElementBounds.Fixed(0, 0, 10, 10)), "static");
        mod.AfterExtraGuis(dialog, capi);
        Assert.Equal(2, recorder.Warnings.Count);
        Assert.Equal(StaticWarning(typeof(OtherProbe)), recorder.Warnings[1]);
    }

    [GameInstalledFact]
    public void StaticOnlyForeignElement_NoFallbackQueued_NoSentence_AndTheDrawerContinues()
    {
        // The drawer no longer converts (no host): no fallback, so it adopts and measures as usual.
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        d.AddForeignElement(new Probe(ElementBounds.Fixed(0, 0, 10, 10)), "static");
        d.ShiftOwnRowsFrom(6, 20);
        d.AddForeign(0, 122, 90, 20);

        mod.AfterExtraGuis(dialog, capi);

        Assert.Equal(StaticWarning(typeof(Probe)), Assert.Single(recorder.Warnings));
        Assert.Empty(recorder.Enqueued);
        Assert.False(mod.StatsFallbackQueued);
        Assert.Equal(20f, mod.ForeignExtra);
        Assert.Equal(334.0, d.Content.fixedHeight);
        Assert.True(d.Composer.Composed); // a static-only element is no compose reason
    }

    [GameInstalledFact]
    public void StaticOnlyForeignElement_FallbackAlreadyQueued_Continues_AndMayQueueARelayout()
    {
        mod.PutDrawerInUse(dialog, capi, recorder);
        mod.StatsFallbackQueued = true;
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        d.AddForeignElement(new Probe(ElementBounds.Fixed(0, 0, 10, 10)), "static");
        d.AddForeign(0, 314, 240, 45); // 359 > 358: the scrollbar must appear

        mod.AfterExtraGuis(dialog, capi);

        Assert.Equal(StaticWarning(typeof(Probe)), Assert.Single(recorder.Warnings));
        Assert.Equal(45f, mod.ForeignExtra);
        Assert.Equal(new[] { RelayoutTask }, recorder.Enqueued);
        Assert.True(mod.RelayoutPending);
        Assert.False(mod.DrawerFailed);
    }

    [GameInstalledFact]
    public void PopCount_IsSetOnTheStaticElementPath_WithFallback()
    {
        mod.PutDrawerInUse(dialog, capi, recorder);
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        d.AddForeignElement(new Probe(ElementBounds.Fixed(0, 0, 10, 10)), "static"); // a static custom draw
        d.AddForeignElement(mod.NewClip(capi, push: false));                          // and a stray EndClip

        mod.AfterExtraGuis(dialog, capi);

        Assert.Equal(new[] { FallbackTask }, recorder.Enqueued);
        Assert.Equal(0, d.PopCount); // set before the fallback return: the drawer still draws until the recompose
    }

    [GameInstalledFact]
    public void PopCount_IsSetOnTheStaticElementPath_WithoutAStrayEndClip_Is1_ClipLeftOpen_Is2()
    {
        mod.PutDrawerInUse(dialog, capi, recorder);
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        d.AddForeignElement(new Probe(ElementBounds.Fixed(0, 0, 10, 10)), "static");
        mod.AfterExtraGuis(dialog, capi);
        Assert.Equal(1, d.PopCount);

        // No fallback this time (already queued): the continuing path keeps it too.
        DrawerProbe open = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        open.AddForeignElement(new Probe(ElementBounds.Fixed(0, 0, 10, 10)), "static");
        open.AddForeignElement(mod.NewClip(capi, push: true));
        mod.AfterExtraGuis(dialog, capi);
        Assert.Equal(2, open.PopCount);
    }

    [GameInstalledFact]
    public void PopCount_IsSetOnTheStaticElementPath_NoFallback_StrayEndClip_Is0()
    {
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        d.AddForeignElement(new Probe(ElementBounds.Fixed(0, 0, 10, 10)), "static");
        d.AddForeignElement(mod.NewClip(capi, push: false));

        mod.AfterExtraGuis(dialog, capi);

        Assert.Empty(recorder.Enqueued);
        Assert.Equal(0, d.PopCount);
    }

    private static string StaticWarning(Type type)
        => "[BetterUIX] character stats drawer: 'BetterUIX.Tests' adds a static " + type.FullName + " to the stats panel (\"playerstats\"); "
            + "the drawer shows only interactive elements and static texts, so it cannot show it.";

    private const string MismatchWarning = "[BetterUIX] character stats drawer: the rows other mods add to the stats panel still do not fit "
        + "after a relayout (content 359, room 358).";

    [GameInstalledFact]
    public void StaticOnlyChildGroupWrapper_IsNoFallbackReason()
    {
        // BeginChildElements(bounds) adds a GuiElementParent among the static elements only: a wrapper, nothing to draw.
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        d.AddForeignElement(new GuiElementParent(capi, ElementBounds.Fixed(0, 0, 10, 10)), "static");

        mod.AfterExtraGuis(dialog, capi);

        Assert.Empty(recorder.Warnings);
        Assert.Empty(recorder.Enqueued);
        Assert.True(d.Composer.Composed);
    }

    [GameInstalledFact]
    public void InteractiveElementMissingFromTheDrawOrder_TriggersACompose()
    {
        // A mod added an element without Compose(): vanilla would never draw it. The drawer composes (needs native Cairo here, so the
        // compose itself throws; the attempt is what is observed: Composed was cleared for it).
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        d.AddForeignElement(new Probe(ElementBounds.Fixed(0, 0, 10, 10)), "uncomposed");

        Assert.ThrowsAny<Exception>(() => mod.AfterExtraGuis(dialog, capi));

        Assert.False(d.Composer.Composed);
        Assert.Empty(recorder.Warnings);
    }

    [GameInstalledFact]
    public void UncomposedComposer_TriggersACompose()
    {
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        d.Composer.Composed = false; // a mod set Composed = false and never called Compose()

        Assert.ThrowsAny<Exception>(() => mod.AfterExtraGuis(dialog, capi));

        Assert.False(d.Composer.Composed);
    }

    [GameInstalledFact]
    public void EverythingComposedAndDrawn_NoCompose()
    {
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        d.AddForeignElement(new Probe(ElementBounds.Fixed(0, 0, 10, 10)));

        mod.AfterExtraGuis(dialog, capi); // would throw if it composed

        Assert.True(d.Composer.Composed);
    }

    [GameInstalledFact]
    public void AfterExtraGuis_Collapsed_NeverQueuesARelayout()
    {
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: false, isRelayout: false);
        d.AddForeign(0, 314, 240, 45);

        mod.AfterExtraGuis(dialog, capi);

        Assert.Empty(recorder.Enqueued);
        Assert.Equal(45f, mod.ForeignExtra);
        Assert.Equal(359.0, d.Content.fixedHeight);
    }

    [GameInstalledFact]
    public void AfterExtraGuis_AlreadyScrolling_GrowsTheRangeInPlace()
    {
        // Window 250: viewport 230 < 314, the scrollbar is there already; more rows only grow the range.
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 250f, expanded: true, isRelayout: false);
        d.ShiftOwnRowsFrom(6, 20);
        d.AddForeign(0, 122, 90, 20);

        mod.AfterExtraGuis(dialog, capi);

        Assert.Empty(recorder.Enqueued);
        Assert.Equal(20f, mod.ForeignExtra);
        Assert.Equal(334.0, d.Content.fixedHeight);
    }

    [GameInstalledFact]
    public void AfterExtraGuis_ScrollbarMustGo_QueuesARelayout()
    {
        // Composed scrolling with a stale foreign extra (window 378, rows 314 + 60): the foreign rows are gone now.
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false, extra: 60f);
        Assert.Equal(374f, d.ContentHeight);

        mod.AfterExtraGuis(dialog, capi);

        Assert.Equal(0f, mod.ForeignExtra);
        Assert.True(mod.RelayoutPending);
        Assert.Equal(new[] { RelayoutTask }, recorder.Enqueued);
    }

    [GameInstalledFact]
    public void AfterExtraGuis_TheDrawerIsNotThePlayerstatsComposerAnyMore_DoesNothing()
    {
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        d.AddForeign(0, 314, 240, 45);
        mod.ForeignExtra = 7f;
        // A mod (or vanilla's fallback) replaced "playerstats".
        mod.SetPlayerstats(dialog, capi);

        mod.AfterExtraGuis(dialog, capi);

        Assert.Equal(7f, mod.ForeignExtra);
        Assert.Equal(314.0, d.Content.fixedHeight);
        Assert.Empty(recorder.Enqueued);
    }

    [GameInstalledFact]
    public void AfterExtraGuis_ForAnotherDialog_DoesNothing()
    {
        mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        mod.ForeignExtra = 7f;

        mod.AfterExtraGuis(mod.NewDialog(), capi);

        Assert.Equal(7f, mod.ForeignExtra);
    }

    [GameInstalledFact]
    public void AfterExtraGuis_Failing_IsContainedByAfterCompose_ErrorOnce_AndTheStatsFallback()
    {
        mod.PutDrawerInUse(dialog, capi, recorder);
        DrawerProbe d = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        d.BreakElements(); // GuiComposer.staticElements unreadable: AfterExtraGuis throws

        AfterCompose();

        string error = Assert.Single(recorder.Errors);
        Assert.StartsWith("[BetterUIX] Character window: adopting other mods' stats panel elements into the stats drawer failed; "
            + "switching the stats panel to the vanilla window for this session: ", error);
        Assert.Equal(new[] { FallbackTask }, recorder.Enqueued);
        Assert.True(mod.DrawerFailed);
        Assert.Null(mod.CurrentDrawer);

        // Logged once per session.
        DrawerProbe again = mod.InstallDrawerState(dialog, capi, 378f, expanded: true, isRelayout: false);
        again.BreakElements();
        AfterCompose();
        Assert.Single(recorder.Errors);
    }

    [GameInstalledFact]
    public void DrawerFailForSession_ClearedByReset()
    {
        Assert.False(mod.DrawerFailed);
        mod.FailDrawerForSession();
        Assert.True(mod.DrawerFailed);
        mod.ResetDrawer();
        Assert.False(mod.DrawerFailed);
        // No host: the drawer is never in use.
        Assert.False(mod.ConvertsFor(dialog));
    }

    [GameInstalledFact]
    public void HostDispose_ResetsTheWindowAndDrawerSessionState()
    {
        string[] resets = mod.ResetCallsOf("BetterUIX.Vanilla.VanillaUiHost", "Dispose");
        Assert.Contains("BetterUIX.Vanilla.UixCharacterWindow.Reset", resets);
        Assert.Contains("BetterUIX.Vanilla.CharacterStatsDrawerPatch.Reset", resets);
        Assert.Contains("BetterUIX.Vanilla.CharacterEnvironmentPatch.Reset", resets);
    }

    // ---------- helpers ----------

    private void AfterCompose() => mod.AfterCompose(dialog, capi);

    private void Subscribe(params Delegate[] handlers) => mod.Subscribe(dialog, handlers);

    private static Delegate ForeignThrow(string message) => new Action(() => throw new InvalidOperationException(message));

    private static Delegate ForeignThrow2(string message) => new Action(() => throw new NotSupportedException(message));

    /// <summary>A static parameterless handler whose method belongs to <paramref name="module"/> (classified by that assembly).</summary>
    private static Delegate Thrower(Module module, string message)
    {
        var method = new DynamicMethod("ThrowingExtraGuis", typeof(void), Type.EmptyTypes, module, skipVisibility: true);
        EmitThrow(method.GetILGenerator(), message);
        return method.CreateDelegate(typeof(Action));
    }

    private static Delegate Nop(Module module)
    {
        var method = new DynamicMethod("NopExtraGuis", typeof(void), Type.EmptyTypes, module, skipVisibility: true);
        method.GetILGenerator().Emit(OpCodes.Ret);
        return method.CreateDelegate(typeof(Action));
    }

    /// <summary>A handler whose method belongs to <paramref name="module"/>, closed over <paramref name="target"/> (Delegate.Target).</summary>
    private static Delegate Bound(Module module, object target)
    {
        var method = new DynamicMethod("BoundExtraGuis", typeof(void), new[] { typeof(object) }, module, skipVisibility: true);
        method.GetILGenerator().Emit(OpCodes.Ret);
        Delegate d = method.CreateDelegate(typeof(Action), target);
        Assert.Same(target, d.Target);
        return d;
    }

    private static Delegate BoundThrower(Module module, object target, string message)
    {
        var method = new DynamicMethod("BoundThrowingExtraGuis", typeof(void), new[] { typeof(object) }, module, skipVisibility: true);
        EmitThrow(method.GetILGenerator(), message);
        return method.CreateDelegate(typeof(Action), target);
    }

    private static void EmitThrow(ILGenerator il, string message)
    {
        il.Emit(OpCodes.Ldstr, message);
        il.Emit(OpCodes.Newobj, typeof(InvalidOperationException).GetConstructor(new[] { typeof(string) })!);
        il.Emit(OpCodes.Throw);
    }

    private readonly record struct Described(string? Assembly, string? Owner, string Handler, string Display, string Origin);

    /// <summary>Vanilla's default stats: Nutrition heading + 5 bars, Physical heading + 8 values (rows 314 high).</summary>
    private static readonly BetterUIX.Controls.Vanilla.UixStatsDrawerRowKind[] DefaultRows =
        new[] { BetterUIX.Controls.Vanilla.UixStatsDrawerRowKind.Header }
            .Concat(Enumerable.Repeat(BetterUIX.Controls.Vanilla.UixStatsDrawerRowKind.Bar, 5))
            .Concat(new[] { BetterUIX.Controls.Vanilla.UixStatsDrawerRowKind.Header })
            .Concat(Enumerable.Repeat(BetterUIX.Controls.Vanilla.UixStatsDrawerRowKind.Value, 8))
            .ToArray();

    /// <summary>A plain element (no textures, no Cairo, not a static text, so never adopted).</summary>
    private sealed class Probe : GuiElement
    {
        public Probe(ElementBounds bounds) : base(null!, bounds)
        {
        }
    }

    /// <summary>A second plain element type (the static-element Warning is per owner AND type).</summary>
    private sealed class OtherProbe : GuiElement
    {
        public OtherProbe(ElementBounds bounds) : base(null!, bounds)
        {
        }
    }

    /// <summary>A hand-made composed drawer (<see cref="ModUnderTest.InstallDrawerState"/>) and what a mod's handler does to it.</summary>
    private sealed class DrawerProbe
    {
        private readonly object state;
        private int foreignCount;

        public DrawerProbe(object state, GuiComposer composer, ElementBounds content, GuiElement clipEnd)
        {
            this.state = state;
            Composer = composer;
            Content = content;
            ClipEnd = clipEnd;
            Elements = (Dictionary<string, GuiElement>)ComposerField("staticElements").GetValue(composer)!;
            Interactive = (Dictionary<string, GuiElement>)ComposerField("interactiveElements").GetValue(composer)!;
            DrawOrder = (List<GuiElement>)ComposerField("interactiveElementsInDrawOrder").GetValue(composer)!;
        }

        private static FieldInfo ComposerField(string name)
            => typeof(GuiComposer).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!;

        public GuiComposer Composer { get; }
        public ElementBounds Content { get; }

        /// <summary>The drawer's <c>StatsDrawerClipEnd</c> (required by the state).</summary>
        public GuiElement ClipEnd { get; }

        /// <summary>GuiComposer.staticElements (every element), interactiveElements and interactiveElementsInDrawOrder.</summary>
        public Dictionary<string, GuiElement> Elements { get; }
        public Dictionary<string, GuiElement> Interactive { get; }
        public List<GuiElement> DrawOrder { get; }
        public List<(GuiElement Element, int Row)> OwnRows { get; } = new();

        /// <summary>The drawer state's current scroll content height.</summary>
        public float ContentHeight => (float)state.GetType().GetProperty("ContentHeight")!.GetValue(state)!;

        public int PopCount => (int)ClipEnd.GetType().GetProperty("PopCount")!.GetValue(ClipEnd)!;

        /// <summary>An interactive element as <c>AddInteractiveElement</c> + <c>Compose()</c> leave it (both lists and the draw order).</summary>
        public void AddComposed(string key, GuiElement element)
        {
            Elements[key] = element;
            Interactive[key] = element;
            DrawOrder.Add(element);
        }

        /// <summary>A foreign element in the composer as a mod's handler leaves it.</summary>
        /// <param name="element">The element (its bounds already parented).</param>
        /// <param name="how">composed: interactive and drawn; uncomposed: interactive, not in the draw order (added without
        /// <c>Compose()</c>); static: only among the static elements (drawn into the baked static texture).</param>
        public void AddForeignElement(GuiElement element, string how = "composed")
        {
            string key = "foreign-" + ++foreignCount;
            switch (how)
            {
                case "composed":
                    AddComposed(key, element);
                    break;
                case "uncomposed":
                    Elements[key] = element;
                    Interactive[key] = element;
                    break;
                case "static":
                    Elements[key] = element;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(how));
            }
        }

        /// <summary>Shifts our row elements from row <paramref name="row"/> on down by fixedY (Gourmand's ShiftElementsDown).</summary>
        public void ShiftOwnRowsFrom(int row, double by)
        {
            foreach ((GuiElement element, int r) in OwnRows)
            {
                if (r >= row)
                {
                    element.Bounds.fixedY += by;
                }
            }
        }

        /// <summary>A foreign element (unscaled box) in the content box, or a direct child of the composer's bounds.</summary>
        public void AddForeign(double x, double y, double w, double h, bool inContent = true)
        {
            var element = new Probe(ElementBounds.Fixed(x, y, w, h));
            (inContent ? Content : Composer.Bounds).WithChild(element.Bounds);
            AddForeignElement(element);
        }

        /// <summary>Makes <c>GuiComposer.staticElements</c> unreadable (null).</summary>
        public void BreakElements() => typeof(GuiComposer).GetField("staticElements", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(Composer, null);
    }

    /// <summary>Reflection access to the internals of the loaded mod.</summary>
    private sealed class ModUnderTest
    {
        public Assembly Assembly { get; }
        private readonly MainMenuApiGuardTests.GameLoadContext context;
        private readonly Type window;
        private readonly Type drawerPatch;
        private readonly Type drawer;
        private readonly Type environmentPatch;
        private readonly Type host;
        private readonly Type runtime;
        private readonly Type tabs;
        private readonly Type dialogType;
        private readonly FieldInfo extraGuis;

        public ModUnderTest()
        {
            context = new MainMenuApiGuardTests.GameLoadContext(MainMenuApiGuardTests.GameDir);
            context.LoadFromAssemblyPath(MainMenuApiGuardTests.GameLibPath);
            Assembly = context.LoadFromAssemblyPath(MainMenuApiGuardTests.FindModAssembly());
            window = ModType("BetterUIX.Vanilla.UixCharacterWindow");
            drawerPatch = ModType("BetterUIX.Vanilla.CharacterStatsDrawerPatch");
            drawer = ModType("BetterUIX.Vanilla.UixCharacterStatsDrawer");
            environmentPatch = ModType("BetterUIX.Vanilla.CharacterEnvironmentPatch");
            host = ModType("BetterUIX.Vanilla.VanillaUiHost");
            runtime = ModType("BetterUIX.Controls.Core.UixRuntime");
            tabs = ModType("BetterUIX.Controls.Controls.UixTabs");
            MethodInfo afterCompose = window.GetMethod("AfterCompose", Static)!;
            dialogType = afterCompose.GetParameters()[0].ParameterType;
            Assert.Equal("Vintagestory.Client.NoObf.GuiDialogCharacter", dialogType.FullName);
            extraGuis = dialogType.GetField("ComposeExtraGuis", Instance)
                ?? throw new InvalidOperationException("GuiDialogCharacter.ComposeExtraGuis backing field not found");
        }

        private Type ModType(string name) => Assembly.GetType(name, throwOnError: true)!;

        public void ResetAll()
        {
            ResetWindow();
            ResetDrawer();
            environmentPatch.GetMethod("Reset", Static)!.Invoke(null, null);
            host.GetProperty("Current", Static)!.SetValue(null, null);
            runtime.GetProperty("Current", Static)!.SetValue(null, null);
            drawer.GetField("dialogField", Static)!.SetValue(null, null);
        }

        public void ResetWindow() => window.GetMethod("Reset", Static)!.Invoke(null, null);

        public void ResetDrawer() => drawerPatch.GetMethod("Reset", Static)!.Invoke(null, null);

        public object NewDialog()
        {
            object dialog = RuntimeHelpers.GetUninitializedObject(dialogType);
            FieldInfo composers = FindField(dialogType, "Composers");
            composers.SetValue(dialog, Activator.CreateInstance(composers.FieldType, dialog));
            return dialog;
        }

        public object NewOwnObject() => RuntimeHelpers.GetUninitializedObject(tabs);

        /// <summary>Wires the statics so that <c>CharacterStatsDrawerPatch.ConvertsFor(dialog)</c> is true (see the class summary).</summary>
        public void PutDrawerInUse(object dialog, ICoreClientAPI capi, Recorder recorder)
        {
            Type extraType = context.LoadFromAssemblyName(new AssemblyName("VSEssentials"))
                .GetType("Vintagestory.GameContent.CharacterExtraDialogs", throwOnError: true)!;
            FieldInfo dlg = extraType.GetField("dlg", Instance) ?? throw new InvalidOperationException("CharacterExtraDialogs.dlg not found");
            object extra = RuntimeHelpers.GetUninitializedObject(extraType);
            dlg.SetValue(extra, dialog);
            recorder.ModSystem = extra;

            drawer.GetField("dialogField", Static)!.SetValue(null, dlg);
            drawerPatch.GetField("extraType", Static)!.SetValue(null, extraType);
            drawerPatch.GetField("applied", Static)!.SetValue(null, true);
            runtime.GetProperty("Current", Static)!.SetValue(null, RuntimeHelpers.GetUninitializedObject(runtime));

            Type configType = ModType("BetterUIX.Controls.Vanilla.UixVanillaUiConfig");
            object config = Activator.CreateInstance(configType)!;
            object hostInstance = Activator.CreateInstance(host, Instance, null, new object[] { capi, capi.Logger, config }, null)!;
            host.GetProperty("Current", Static)!.SetValue(null, hostInstance);

            // The window counts as BetterUIX-composed: Composers["playercharacter"] holds a UixTabs under the strip key.
            var composer = (GuiComposer)Activator.CreateInstance(typeof(GuiComposer), Instance, null,
                new object[] { capi, ElementBounds.Fixed(0, 0, 1, 1), "playercharacter" }, null)!;
            var elements = (Dictionary<string, GuiElement>)typeof(GuiComposer).GetField("interactiveElements", Instance)!.GetValue(composer)!;
            elements[(string)window.GetField("TabsKey", Static)!.GetValue(null)!] = (GuiElement)NewOwnObject();
            SetComposer(dialog, (string)window.GetField("ComposerKey", Static)!.GetValue(null)!, composer);
        }

        public void Subscribe(object dialog, Delegate[] handlers)
        {
            Delegate? combined = null;
            foreach (Delegate handler in handlers)
            {
                Assert.Equal(extraGuis.FieldType, handler.GetType());
                combined = Delegate.Combine(combined, handler);
            }
            extraGuis.SetValue(dialog, combined);
        }

        public void AfterCompose(object? dialog, ICoreClientAPI capi)
        {
            try
            {
                window.GetMethod("AfterCompose", Static)!.Invoke(null, new[] { dialog, capi });
            }
            catch (TargetInvocationException ex) when (ex.InnerException is not null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            }
        }

        public IList ExtraGuiSubscribers(object dialog, ICoreClientAPI capi)
            => (IList)window.GetMethod("ExtraGuiSubscribers", Static)!.Invoke(null, new[] { dialog, capi })!;

        public Described Describe(object entry)
        {
            object subscriber = entry.GetType().GetField("Item2")!.GetValue(entry)!;
            Type t = subscriber.GetType();
            return new Described((string?)t.GetProperty("Assembly")!.GetValue(subscriber), (string?)t.GetProperty("Owner")!.GetValue(subscriber),
                (string)t.GetProperty("Handler")!.GetValue(subscriber)!, (string)t.GetProperty("DisplayOwner")!.GetValue(subscriber)!,
                t.GetProperty("EffectiveOrigin")!.GetValue(subscriber)!.ToString()!);
        }

        public bool StatsFallbackQueued
        {
            get => (bool)window.GetField("statsFallbackQueued", Static)!.GetValue(null)!;
            set => window.GetField("statsFallbackQueued", Static)!.SetValue(null, value);
        }

        public bool DrawerFailed => (bool)drawerPatch.GetField("failed", Static)!.GetValue(null)!;

        public void SetDrawerFailed(bool value) => drawerPatch.GetField("failed", Static)!.SetValue(null, value);

        public void FailDrawerForSession() => drawerPatch.GetMethod("FailForSession", Static)!.Invoke(null, null);

        public bool ConvertsFor(object dialog) => (bool)drawerPatch.GetMethod("ConvertsFor", Static)!.Invoke(null, new[] { dialog })!;

        // ----- UixCharacterStatsDrawer session state and AfterExtraGuis -----

        public object? CurrentDrawer => drawer.GetField("current", Static)!.GetValue(null);

        public float ForeignExtra
        {
            get => (float)drawer.GetField("foreignExtra", Static)!.GetValue(null)!;
            set => drawer.GetField("foreignExtra", Static)!.SetValue(null, value);
        }

        /// <summary>A relayout task is queued and has not run yet (no second one is queued meanwhile).</summary>
        public bool RelayoutPending
        {
            get => (bool)drawer.GetField("relayoutPending", Static)!.GetValue(null)!;
            set => drawer.GetField("relayoutPending", Static)!.SetValue(null, value);
        }

        /// <summary>The queued relayout's recompose is running (its compose is the relayout).</summary>
        public bool RelayoutComposing
        {
            get => (bool)drawer.GetField("relayoutComposing", Static)!.GetValue(null)!;
            set => drawer.GetField("relayoutComposing", Static)!.SetValue(null, value);
        }

        public float ScrollValue
        {
            get => (float)drawer.GetField("scrollValue", Static)!.GetValue(null)!;
            set => drawer.GetField("scrollValue", Static)!.SetValue(null, value);
        }

        /// <summary>The drawer's private <c>Scroll(state, value)</c> (the scrollbar callback) on the current state.</summary>
        public void Scroll(float value) => drawer.GetMethod("Scroll", Static)!.Invoke(null, new[] { CurrentDrawer!, value });

        public void RecomposeContained(object? dialog, ICoreClientAPI capi, string what)
            => window.GetMethod("RecomposeContained", Static)!.Invoke(null, new[] { dialog, capi, what });

        /// <summary>Sets vanilla's <c>GuiDialog.opened</c> (what <c>IsOpened()</c> reads).</summary>
        public void SetOpened(object dialog, bool opened) => FindField(dialogType, "opened").SetValue(dialog, opened);

        /// <summary>A vanilla (internal) clip element: <c>BeginClip</c> adds one that pushes, <c>EndClip</c> one that pops.</summary>
        public GuiElement NewClip(ICoreClientAPI capi, bool push)
        {
            Type clip = typeof(GuiElement).Assembly.GetType("Vintagestory.API.Client.GuiElementClip", throwOnError: true)!;
            return (GuiElement)Activator.CreateInstance(clip, Instance, null, new object[] { capi, push, ElementBounds.Fixed(0, 0, 10, 10) }, null)!;
        }

        public void AfterExtraGuis(object dialog, ICoreClientAPI capi)
        {
            try
            {
                drawer.GetMethod("AfterExtraGuis", Static)!.Invoke(null, new[] { dialog, capi });
            }
            catch (TargetInvocationException ex) when (ex.InnerException is not null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            }
        }

        /// <summary>Installs a fresh (never composed) composer under <c>"playerstats"</c>.</summary>
        public GuiComposer SetPlayerstats(object dialog, ICoreClientAPI capi)
        {
            var composer = (GuiComposer)Activator.CreateInstance(typeof(GuiComposer), Instance, null,
                new object[] { capi, ElementBounds.Fixed(0, 0, 260, 378), PlayerstatsKey }, null)!;
            SetComposer(dialog, PlayerstatsKey, composer);
            return composer;
        }

        private string PlayerstatsKey => (string)drawer.GetField("ComposerKey", Static)!.GetValue(null)!;

        /// <summary>
        /// What <c>UixCharacterStatsDrawer.Compose</c> leaves behind, by hand (no Cairo): a <c>"playerstats"</c> composer on the dialog
        /// whose static elements are probe elements at the drawer's row boxes (label box per row, bar / value box), children of one
        /// content box, tracked as own rows; and the drawer state (<c>current</c>) for the mod's own geometry of the default rows
        /// (<c>Compute(windowHeight, rows, extra)</c>).
        /// </summary>
        public DrawerProbe InstallDrawerState(object dialog, ICoreClientAPI capi, float windowHeight, bool expanded, bool isRelayout,
            float extra = 0f)
        {
            Type layout = ModType("BetterUIX.Controls.Vanilla.UixCharacterStatsDrawerLayout");
            Type kindType = ModType("BetterUIX.Controls.Vanilla.UixStatsDrawerRowKind");
            Array kinds = Array.CreateInstance(kindType, DefaultRows.Length);
            for (int i = 0; i < DefaultRows.Length; i++)
            {
                kinds.SetValue(Enum.ToObject(kindType, (int)DefaultRows[i]), i);
            }
            MethodInfo compute = layout.GetMethod("Compute", Static,
                new[] { typeof(float), typeof(IReadOnlyList<>).MakeGenericType(kindType), typeof(float) })!;
            object geometry = compute.Invoke(null, new object[] { windowHeight, kinds, extra })!;
            float contentHeight = (float)geometry.GetType().GetProperty("ContentHeight")!.GetValue(geometry)!;

            // The same numbers from the test host's copy of the layout (identical source).
            BetterUIX.Controls.Vanilla.UixCharacterStatsDrawerGeometry g =
                BetterUIX.Controls.Vanilla.UixCharacterStatsDrawerLayout.Compute(windowHeight, DefaultRows, extra);
            Assert.Equal(g.ContentHeight, contentHeight);

            GuiComposer composer = SetPlayerstats(dialog, capi);
            ElementBounds content = ElementBounds.Fixed(0, 0, g.Viewport.Width, g.ContentHeight);
            var clipEnd = (GuiElement)Activator.CreateInstance(ModType("BetterUIX.Vanilla.StatsDrawerClipEnd"), Instance, null,
                new object[] { capi }, null)!;

            Type stateType = drawer.GetNestedType("DrawerState", BindingFlags.NonPublic)!;
            object state = Activator.CreateInstance(stateType, nonPublic: true)!;
            void Set(string name, object value) => stateType.GetProperty(name)!.SetValue(state, value);
            Set("Dialog", dialog);
            Set("Composer", composer);
            Set("Content", content);
            Set("Geometry", geometry);
            Set("RowsHeight", BetterUIX.Controls.Vanilla.UixCharacterStatsDrawerLayout.ContentHeight(DefaultRows));
            Set("Expanded", expanded);
            Set("IsRelayout", isRelayout);
            Set("ContentHeight", contentHeight);
            Set("ClipEnd", clipEnd);
            var own = (HashSet<GuiElement>)stateType.GetProperty("Own")!.GetValue(state)!;
            var rows = (Dictionary<GuiElement, (double, float)>)stateType.GetProperty("Rows")!.GetValue(state)!;

            var probe = new DrawerProbe(state, composer, content, clipEnd);
            probe.AddComposed("betteruix-stats-clip-end", clipEnd);
            own.Add(clipEnd);
            for (int i = 0; i < g.Rows.Count; i++)
            {
                BetterUIX.Controls.Vanilla.UixStatsDrawerRow row = g.Rows[i];
                var boxes = new List<BetterUIX.Controls.Rendering.UixRect> { BetterUIX.Controls.Vanilla.UixCharacterStatsDrawerLayout.LabelBox(row) };
                if (row.Kind != BetterUIX.Controls.Vanilla.UixStatsDrawerRowKind.Header && row.Kind != BetterUIX.Controls.Vanilla.UixStatsDrawerRowKind.Note)
                {
                    boxes.Add(row.Value);
                }
                foreach (BetterUIX.Controls.Rendering.UixRect box in boxes)
                {
                    var element = new Probe(ElementBounds.Fixed(box.X, box.Y, box.Width, box.Height));
                    content.WithChild(element.Bounds);
                    probe.AddComposed("own-" + probe.Elements.Count, element);
                    own.Add(element);
                    rows[element] = (element.Bounds.fixedY, row.Row.Bottom);
                    probe.OwnRows.Add((element, i));
                }
            }
            // As Compose() leaves it: composed, every interactive element in the draw order.
            composer.Composed = true;
            drawer.GetField("current", Static)!.SetValue(null, state);
            return probe;
        }

        public object? Placeholder => environmentPatch.GetField("placeholder", Static)!.GetValue(null);

        /// <summary>Installs a real (never composed) composer as the environment placeholder, as the environment prefix does.</summary>
        public object InstallPlaceholder(object dialog, ICoreClientAPI capi)
        {
            object composer = Activator.CreateInstance(typeof(GuiComposer), Instance, null,
                new object[] { capi, ElementBounds.Fixed(0, 0, 1, 1), EnvironmentKey }, null)!;
            environmentPatch.GetField("placeholder", Static)!.SetValue(null, composer);
            SetComposer(dialog, EnvironmentKey, composer);
            Assert.Same(composer, EnvironmentComposer(dialog));
            return composer;
        }

        public object? EnvironmentComposer(object dialog)
        {
            object composers = FindField(dialogType, "Composers").GetValue(dialog)!;
            PropertyInfo indexer = composers.GetType().GetProperty("Item", new[] { typeof(string) })!;
            return indexer.GetValue(composers, new object[] { EnvironmentKey });
        }

        private string EnvironmentKey => (string)environmentPatch.GetField("EnvironmentComposerKey", Static)!.GetValue(null)!;

        private void SetComposer(object dialog, string key, object composer)
        {
            object composers = FindField(dialogType, "Composers").GetValue(dialog)!;
            PropertyInfo indexer = composers.GetType().GetProperty("Item", new[] { typeof(string) })!;
            indexer.SetValue(composers, composer, new object[] { key });
        }

        /// <summary>Full names ("Namespace.Type.Method") of the static methods named Reset that a method's IL calls.</summary>
        public string[] ResetCallsOf(string typeName, string methodName)
        {
            MethodInfo method = ModType(typeName).GetMethod(methodName, Instance | Static, Type.EmptyTypes)!;
            byte[] il = method.GetMethodBody()!.GetILAsByteArray()!;
            var found = new List<string>();
            // call = 0x28 followed by a 4-byte method token; scan every offset (a false positive token just fails to resolve).
            for (int i = 0; i + 4 < il.Length; i++)
            {
                if (il[i] != 0x28)
                {
                    continue;
                }
                int token = BitConverter.ToInt32(il, i + 1);
                try
                {
                    if (method.Module.ResolveMethod(token) is MethodInfo callee && callee.Name == "Reset" && callee.IsStatic)
                    {
                        found.Add(callee.DeclaringType!.FullName + "." + callee.Name);
                    }
                }
                catch (ArgumentException)
                {
                }
            }
            return found.ToArray();
        }

        private static FieldInfo FindField(Type type, string name)
        {
            for (Type? t = type; t is not null; t = t.BaseType)
            {
                if (t.GetField(name, Instance | BindingFlags.DeclaredOnly) is { } field)
                {
                    return field;
                }
            }
            throw new InvalidOperationException($"{type.FullName}.{name} not found");
        }
    }

    /// <summary>What the fake client API saw and how it misbehaves.</summary>
    private sealed class Recorder
    {
        public List<string> Warnings { get; } = new();
        public List<string> Errors { get; } = new();
        public List<string> Others { get; } = new();
        public List<string> Enqueued { get; } = new();

        /// <summary>The queued main-thread tasks, in order (index-aligned with <see cref="Enqueued"/>); tests run them by hand.</summary>
        public List<Action> Tasks { get; } = new();
        public int EnqueueAttempts { get; set; }
        public bool ThrowOnEnqueue { get; set; }
        public int ModsCalls { get; set; }
        public bool ThrowOnMods { get; set; }
        public object? ModSystem { get; set; }
    }

    /// <summary>
    /// A client API whose interface-typed getters return recording fakes of their own: the logger's <c>Warning</c> / <c>Error</c>
    /// calls, <c>EnqueueMainThreadTask</c> (may throw) and <c>ModLoader.Mods</c> reads (may throw; else empty) are recorded;
    /// <c>ModLoader.GetModSystem(name)</c> returns <see cref="Recorder.ModSystem"/>; everything else returns default.
    /// </summary>
    public class RecordingApi : DispatchProxy
    {
        private object recorder = null!;

        internal static ICoreClientAPI Create(object recorder)
        {
            ICoreClientAPI api = Create<ICoreClientAPI, RecordingApi>();
            ((RecordingApi)(object)api).recorder = recorder;
            return api;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod is null)
            {
                return null;
            }
            var rec = (Recorder)recorder;
            string name = targetMethod.Name;
            if (targetMethod.DeclaringType?.Name is "ILogger" or "LoggerBase" && args is { Length: > 0 } && args[0] is string format)
            {
                string text = args.Length > 1 && args[1] is object?[] values ? string.Format(format, values) : format;
                (name == "Warning" ? rec.Warnings : name == "Error" ? rec.Errors : rec.Others).Add(text);
            }
            switch (name)
            {
                case "EnqueueMainThreadTask":
                    rec.EnqueueAttempts++;
                    if (rec.ThrowOnEnqueue)
                    {
                        throw new InvalidOperationException("enqueue failed");
                    }
                    rec.Enqueued.Add(args is { Length: > 1 } ? args[1]?.ToString() ?? "" : "");
                    rec.Tasks.Add(args is { Length: > 0 } && args[0] is Action task ? task : () => { });
                    return null;
                case "get_Mods":
                    rec.ModsCalls++;
                    if (rec.ThrowOnMods)
                    {
                        throw new InvalidOperationException("mods failed");
                    }
                    break;
                case "GetModSystem" when !targetMethod.IsGenericMethod:
                    return rec.ModSystem;
            }
            Type type = targetMethod.ReturnType;
            if (type == typeof(void))
            {
                return null;
            }
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            {
                return Array.CreateInstance(type.GetGenericArguments()[0], 0);
            }
            if (type.IsInterface && name.StartsWith("get_", StringComparison.Ordinal))
            {
                object proxy = DispatchProxy.Create(type, typeof(RecordingApi));
                ((RecordingApi)proxy).recorder = recorder;
                return proxy;
            }
            return type.IsValueType ? Activator.CreateInstance(type) : null;
        }
    }
}
