using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Tests.Theme;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Run 2 item m1: pure rules of the main-menu confirmation (<see cref="UixMainMenuConfirm"/>): question classification (tone and
/// icon from the answer handler / composer sub-code), footer buttons, card width preset (D17) and the body height cap.
/// </summary>
public class UixMainMenuConfirmTests
{
    private const string Client = "Vintagestory.Client.";

    // ---------- PreferredWidth (D17: small 360 for a short question, else default 480) ----------

    [Fact]
    public void PreferredWidth_ShortQuestion_Small()
        => Assert.Equal(360f, UixMainMenuConfirm.PreferredWidth("Really delete world 'Riverlands'?"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void PreferredWidth_NullOrEmpty_Small(string? vtml) => Assert.Equal(360f, UixMainMenuConfirm.PreferredWidth(vtml));

    [Fact]
    public void PreferredWidth_101NonSpaceChars_Default()
        => Assert.Equal(480f, UixMainMenuConfirm.PreferredWidth(new string('a', 101)));

    [Fact]
    public void PreferredWidth_100CharsOfWordsUpTo32_Small()
    {
        string text = string.Join(" ", new string('a', 32), new string('b', 32), new string('c', 32), "d");
        Assert.Equal(100, text.Length);
        Assert.Equal(360f, UixMainMenuConfirm.PreferredWidth(text));
    }

    [Fact]
    public void PreferredWidth_ShortWords_100Small_101Default()
    {
        string text = string.Join(" ", Enumerable.Repeat("word", 20)) + "x";
        Assert.Equal(100, text.Length);
        Assert.Equal(360f, UixMainMenuConfirm.PreferredWidth(text));
        Assert.Equal(480f, UixMainMenuConfirm.PreferredWidth(text + "y"));
    }

    [Fact]
    public void PreferredWidth_WordOf33_Default_WordOf32_Small()
    {
        Assert.Equal(480f, UixMainMenuConfirm.PreferredWidth("Open " + new string('w', 33)));
        Assert.Equal(360f, UixMainMenuConfirm.PreferredWidth("Open " + new string('w', 32)));
    }

    [Fact]
    public void PreferredWidth_UpdateGameVtml_TagsDropped_Small()
    {
        // VS 1.22.7 lang "mainmenu-confirm-updategame" with the version filled in: the link markup is not counted (88 visible chars).
        const string vtml = "Do you wish to update to version 1.22.8 now?<br><br>The change log can be found on "
            + "<a href=\"https://www.vintagestory.at/blog.html/\">our website</a>";
        Assert.Equal(360f, UixMainMenuConfirm.PreferredWidth(vtml));
    }

    [Fact]
    public void PreferredWidth_ExternalLinkQuestion_LongUrlWord_Default()
        => Assert.Equal(480f, UixMainMenuConfirm.PreferredWidth("Open below external link in a browser?\n\nhttps://www.vintagestory.at/blog.html/"));

    [Fact]
    public void PreferredWidth_SurroundingWhitespaceTrimmed()
        => Assert.Equal(360f, UixMainMenuConfirm.PreferredWidth(new string(' ', 60) + new string('a', 32) + new string(' ', 60)));

    // ---------- PlainText ----------

    [Theory]
    [InlineData("a<br/>b &amp; <c", "a\nb & <c")]
    [InlineData("x<BR >y", "x\ny")]
    [InlineData("<strong>Hi</strong>", "Hi")]
    [InlineData("&amp;lt;", "&lt;")]
    [InlineData("&lt;&gt;&quot;&apos;&nbsp;", "<>\"' ")]
    [InlineData("a & b", "a & b")]
    [InlineData("", "")]
    public void PlainText_Cases(string vtml, string expected) => Assert.Equal(expected, UixMainMenuConfirm.PlainText(vtml));

    [Fact]
    public void PlainText_Null_Empty() => Assert.Equal("", UixMainMenuConfirm.PlainText(null));

    // ---------- Classify / ConfirmVariant ----------

    [Fact]
    public void Classify_SingleplayerDelete_DangerTrash()
        => Assert.Equal(new UixMainMenuConfirmLook(UixMainMenuConfirmTone.Danger, UixIcon.Trash),
            UixMainMenuConfirm.Classify(Client + "GuiScreenSingleplayerModify", "OnDidConfirmDelete", null));

    [Fact]
    public void Classify_KillServer_DangerAlertTriangle()
        => Assert.Equal(new UixMainMenuConfirmLook(UixMainMenuConfirmTone.Danger, UixIcon.AlertTriangle),
            UixMainMenuConfirm.Classify(Client + "GuiScreenServerDashboard", "OnDidConfirmKillServer", "x"));

    [Fact]
    public void Classify_OpenUrlSubcode_NormalExternalLink()
        => Assert.Equal(new UixMainMenuConfirmLook(UixMainMenuConfirmTone.Normal, UixIcon.ExternalLink),
            UixMainMenuConfirm.Classify(null, null, "openurl"));

    [Fact]
    public void Classify_Unknown_NormalAlertTriangle()
        => Assert.Equal(new UixMainMenuConfirmLook(UixMainMenuConfirmTone.Normal, UixIcon.AlertTriangle),
            UixMainMenuConfirm.Classify("A", "B", ""));

    [Fact]
    public void Classify_DestructiveWithOpenUrlSubcode_StillDanger()
        => Assert.Equal(new UixMainMenuConfirmLook(UixMainMenuConfirmTone.Danger, UixIcon.Trash),
            UixMainMenuConfirm.Classify(Client + "GuiScreenMultiplayerModify", "OnDidConfirmDelete", UixMainMenuConfirm.OpenUrlSubcode));

    [Theory]
    [InlineData(Client + "GuiScreenSingleplayerModify", null)]
    [InlineData(null, "OnDidConfirmDelete")]
    [InlineData("vintagestory.client.GuiScreenSingleplayerModify", "OnDidConfirmDelete")]
    [InlineData(Client + "GuiScreenSingleplayerModify", "ondidconfirmdelete")]
    public void Classify_PartialOrWrongCaseHandler_Normal(string? type, string? method)
        => Assert.Equal(UixMainMenuConfirmTone.Normal, UixMainMenuConfirm.Classify(type, method, null).Tone);

    [Fact]
    public void ConfirmVariant_DangerIsDanger_NormalIsPrimary()
    {
        Assert.Equal(UixButtonVariant.Danger, new UixMainMenuConfirmLook(UixMainMenuConfirmTone.Danger, UixIcon.Trash).ConfirmVariant);
        Assert.Equal(UixButtonVariant.Primary, new UixMainMenuConfirmLook(UixMainMenuConfirmTone.Normal, UixIcon.AlertTriangle).ConfirmVariant);
    }

    [Fact]
    public void DestructiveHandlers_FiveEntries()
    {
        Assert.Equal(
            new Dictionary<string, UixIcon>
            {
                [Client + "GuiScreenSingleplayerModify.OnDidConfirmDelete"] = UixIcon.Trash,
                [Client + "GuiScreenMultiplayerModify.OnDidConfirmDelete"] = UixIcon.Trash,
                [Client + "GuiScreenServerDashboard.OnDidConfirmDelete"] = UixIcon.Trash,
                [Client + "GuiScreenServerDashboard.OnDidConfirmDeleteAll"] = UixIcon.Trash,
                [Client + "GuiScreenServerDashboard.OnDidConfirmKillServer"] = UixIcon.AlertTriangle,
            }.OrderBy(e => e.Key, StringComparer.Ordinal),
            UixMainMenuConfirm.DestructiveHandlers.OrderBy(e => e.Key, StringComparer.Ordinal));
        foreach (string key in UixMainMenuConfirm.DestructiveHandlers.Keys)
        {
            int dot = key.LastIndexOf('.');
            Assert.Equal(UixMainMenuConfirmTone.Danger, UixMainMenuConfirm.Classify(key[..dot], key[(dot + 1)..], null).Tone);
        }
    }

    [Fact]
    public void Constants()
    {
        Assert.Equal("openurl", UixMainMenuConfirm.OpenUrlSubcode);
        Assert.Equal(100, UixMainMenuConfirm.SmallTextMaxChars);
        Assert.Equal(32, UixMainMenuConfirm.SmallWordMaxChars);
        Assert.Equal(24f, UixMainMenuConfirm.MinBodyHeight);
        Assert.Equal("Vintagestory.Client.GuiScreenConfirmAction", UixMainMenuConfirm.VanillaScreenTypeName);
    }

    // ---------- Footer ----------

    [Fact]
    public void Footer_OnlyCancel_SinglePrimaryCancel()
        => Assert.Equal(new[] { new UixMainMenuConfirmButton(UixMainMenuConfirmRole.Cancel, UixButtonVariant.Primary) },
            UixMainMenuConfirm.Footer(true, UixMainMenuConfirmTone.Danger));

    [Fact]
    public void Footer_Normal_OutlineCancel_PrimaryConfirm()
        => Assert.Equal(
            new[]
            {
                new UixMainMenuConfirmButton(UixMainMenuConfirmRole.Cancel, UixButtonVariant.Outline),
                new UixMainMenuConfirmButton(UixMainMenuConfirmRole.Confirm, UixButtonVariant.Primary),
            },
            UixMainMenuConfirm.Footer(false, UixMainMenuConfirmTone.Normal));

    [Fact]
    public void Footer_Danger_OutlineCancel_DangerConfirm()
        => Assert.Equal(
            new[]
            {
                new UixMainMenuConfirmButton(UixMainMenuConfirmRole.Cancel, UixButtonVariant.Outline),
                new UixMainMenuConfirmButton(UixMainMenuConfirmRole.Confirm, UixButtonVariant.Danger),
            },
            UixMainMenuConfirm.Footer(false, UixMainMenuConfirmTone.Danger));

    // ---------- MaxBodyHeight ----------

    [Theory]
    [InlineData(360f, 53f, 32f, 183f)] // (360 - 2*16) - (53 + 2*20 + 32 + 20)
    [InlineData(1080f, 53f, 32f, 903f)]
    [InlineData(100f, 53f, 32f, 24f)] // floor
    [InlineData(float.NaN, 53f, 32f, 24f)]
    [InlineData(float.PositiveInfinity, 53f, 32f, 24f)]
    public void MaxBodyHeight_Cases(float screen, float title, float button, float expected)
        => Assert.Equal(expected, UixMainMenuConfirm.MaxBodyHeight(screen, title, button));

    [Fact]
    public void MaxBodyHeight_NonFiniteChrome_CountsAsZero()
        => Assert.Equal(360f - 32f - 40f - 20f, UixMainMenuConfirm.MaxBodyHeight(360f, float.NaN, float.NegativeInfinity));
}

/// <summary>The <c>ReplaceMainMenuConfirm</c> switch of <c>betteruix-vanilla.json</c> (run 2 m1; default on, after ShowHomeLayerBehindScreens).</summary>
public class UixVanillaUiConfigMainMenuConfirmKeyTests
{
    [Fact]
    public void Default_On_KeyConstant()
    {
        Assert.True(UixVanillaUiConfig.Default.ReplaceMainMenuConfirm);
        Assert.True(new UixVanillaUiConfig().ReplaceMainMenuConfirm);
        Assert.Equal("ReplaceMainMenuConfirm", UixVanillaUiConfigJson.ReplaceMainMenuConfirmKey);
        Assert.Equal(nameof(UixVanillaUiConfig.ReplaceMainMenuConfirm), UixVanillaUiConfigJson.ReplaceMainMenuConfirmKey);
    }

    [Fact]
    public void Keys_AfterShowHomeLayerBehindScreens_Once_NotInOtherGroups()
    {
        // Merge-stable: later run 2 keys may follow it, so only its predecessor is pinned.
        List<string> keys = UixVanillaUiConfigJson.Keys.ToList();
        Assert.True(keys.IndexOf("ShowHomeLayerBehindScreens") >= 0, "ShowHomeLayerBehindScreens missing from Keys");
        Assert.Equal(keys.IndexOf("ShowHomeLayerBehindScreens") + 1, keys.IndexOf("ReplaceMainMenuConfirm"));
        Assert.Single(keys, k => string.Equals(k, "ReplaceMainMenuConfirm", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain("ReplaceMainMenuConfirm", UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain("ReplaceMainMenuConfirm", UixVanillaUiConfigJson.HudKeys);
        Assert.DoesNotContain("ReplaceMainMenuConfirm", UixVanillaUiConfigJson.ModApiKeys);
    }

    [Theory]
    [InlineData("ReplaceMainMenuConfirm")]
    [InlineData("replacemainmenuconfirm")]
    [InlineData("REPLACEMAINMENUCONFIRM")]
    public void IsKnownKey_CaseInsensitive(string key) => Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));

    [Theory]
    [InlineData("ReplaceMainMenuConfirms")]
    [InlineData("ReplaceMainMenuConfirmation")]
    [InlineData("ReplaceConfirm")]
    public void IsKnownKey_NearMisses_Unknown(string key) => Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SerializeParse_RoundTrips(bool value)
    {
        UixVanillaUiConfig config = UixVanillaUiConfig.Default with { ReplaceMainMenuConfirm = value };
        string text = UixVanillaUiConfigJson.Serialize(config);
        Assert.Contains($"\"ReplaceMainMenuConfirm\": {(value ? "true" : "false")}", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(config, r.Config);
        Assert.Equal(value, r.Config.ReplaceMainMenuConfirm);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Serialize_WrittenAfterShowHomeLayerBehindScreens_BeforeRestyleScrollbars()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default);
        int layer = text.IndexOf("\"ShowHomeLayerBehindScreens\"", StringComparison.Ordinal);
        int confirm = text.IndexOf("\"ReplaceMainMenuConfirm\"", StringComparison.Ordinal);
        int scrollbars = text.IndexOf("\"RestyleScrollbars\"", StringComparison.Ordinal);
        Assert.True(layer >= 0 && confirm > layer && scrollbars > confirm, text);
        Assert.Equal(confirm, text.LastIndexOf("\"ReplaceMainMenuConfirm\"", StringComparison.Ordinal));
    }

    [Fact]
    public void Parse_MissingKey_DefaultsOn_NeedsRewrite_RewriteAddsIt()
    {
        string full = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { ReplaceMainMenu = false });
        string old = Regex.Replace(full, @",?\s*""ReplaceMainMenuConfirm""\s*:\s*true", string.Empty);
        Assert.DoesNotContain("ReplaceMainMenuConfirm", old);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(old);
        Assert.True(r.Config.ReplaceMainMenuConfirm);
        Assert.False(r.Config.ReplaceMainMenu);
        Assert.True(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.False(r.MissingHudKeys);
        Assert.False(r.MissingModApiKeys);
        Assert.Empty(r.Warnings);

        string rewritten = UixVanillaUiConfigJson.Serialize(r.Config);
        Assert.Contains("\"ReplaceMainMenuConfirm\": true", rewritten);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(r.Config, again.Config);
        Assert.False(again.NeedsRewrite);
        Assert.Empty(again.Warnings);
    }

    [Fact]
    public void Parse_Off_OnlyThatSwitch()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "ReplaceMainMenuConfirm": false }""");
        Assert.Equal(new UixVanillaUiConfig { ReplaceMainMenuConfirm = false }, r.Config);
        Assert.True(r.Config.ReplaceMainMenu);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_InvalidValue_DefaultOnWithOneError_NoRewrite()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { ReplaceMainMenuConfirm = false })
            .Replace("\"ReplaceMainMenuConfirm\": false", "\"ReplaceMainMenuConfirm\": \"ask\"");
        Assert.Contains("\"ReplaceMainMenuConfirm\": \"ask\"", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.NeedsRewrite);
        Assert.Contains("ReplaceMainMenuConfirm", Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void EqualityAndHash_IncludeTheKey()
    {
        UixVanillaUiConfig off = UixVanillaUiConfig.Default with { ReplaceMainMenuConfirm = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, new UixVanillaUiConfig { ReplaceMainMenuConfirm = false });
        Assert.Equal(off.GetHashCode(), new UixVanillaUiConfig { ReplaceMainMenuConfirm = false }.GetHashCode());
        // Independent of the in-game confirm dialog switch and of the home layer switch before it.
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { ReplaceConfirmDialog = false });
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { ShowHomeLayerBehindScreens = false });
    }
}

/// <summary>
/// playground/js/mainmenu-confirm-consts.js mirrors <see cref="UixMainMenuConfirm"/> (MAIN_MENU_CONFIRM, MAIN_MENU_CONFIRM_DESTRUCTIVE,
/// OPEN_URL_SUBCODE) and the <see cref="UixModalLayout"/> values it uses (MODAL_LAYOUT); no other exported block.
/// </summary>
public class MainMenuConfirmPlaygroundJsSyncTests
{
    private const string ConfirmJs = "mainmenu-confirm-consts.js";

    [Fact]
    public void MainMenuConfirm_MatchesUixMainMenuConfirmConsts()
        => MainMenuPlaygroundJsSyncTests.AssertConstBlock(ConfirmJs, "MAIN_MENU_CONFIRM", typeof(UixMainMenuConfirm), 3);

    [Fact]
    public void ModalLayout_MatchesUixModalLayoutSubset()
        => MainMenuPlaygroundJsSyncTests.AssertConstSubset(ConfirmJs, "MODAL_LAYOUT", typeof(UixModalLayout),
            nameof(UixModalLayout.SmallWidth), nameof(UixModalLayout.DefaultWidth), nameof(UixModalLayout.BodyPadding),
            nameof(UixModalLayout.ScreenMargin));

    [Fact]
    public void MainMenuConfirmDestructive_MatchesDestructiveHandlers()
    {
        string body = MainMenuPlaygroundJsSyncTests.ObjectLiteralBody(ConfirmJs, "MAIN_MENU_CONFIRM_DESTRUCTIVE");
        body = Regex.Replace(body, @"//[^\n]*", "");
        var js = new List<KeyValuePair<string, string>>();
        foreach (string raw in body.Split(','))
        {
            string entry = raw.Trim();
            if (entry.Length == 0)
            {
                continue;
            }
            Match m = Regex.Match(entry, @"^'(?<k>[^']+)'\s*:\s*'(?<v>[^']+)'$");
            Assert.True(m.Success, $"playground/js/{ConfirmJs}: MAIN_MENU_CONFIRM_DESTRUCTIVE entry '{entry}' is not a 'type.method': 'icon' pair.");
            js.Add(new KeyValuePair<string, string>(m.Groups["k"].Value, m.Groups["v"].Value));
        }
        Assert.Equal(js.Count, js.Select(e => e.Key).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(
            UixMainMenuConfirm.DestructiveHandlers.Select(e => e.Key + "=" + UixIconNames.Name(e.Value)).OrderBy(s => s, StringComparer.Ordinal),
            js.Select(e => e.Key + "=" + e.Value).OrderBy(s => s, StringComparer.Ordinal));
    }

    [Fact]
    public void OpenUrlSubcode_MatchesUixMainMenuConfirm()
    {
        Match m = Regex.Match(MainMenuPlaygroundJsSyncTests.ReadModule(ConfirmJs),
            @"(?m)^export\s+const\s+OPEN_URL_SUBCODE\s*=\s*'(?<v>[^']*)'\s*;");
        Assert.True(m.Success, $"playground/js/{ConfirmJs}: could not find \"export const OPEN_URL_SUBCODE = '...';\".");
        Assert.Equal(UixMainMenuConfirm.OpenUrlSubcode, m.Groups["v"].Value);
    }

    [Fact]
    public void ConfirmJs_HasNoUnsyncedConstBlocks()
        => MainMenuPlaygroundJsSyncTests.AssertNoUnsyncedBlocks(ConfirmJs,
            new[] { "MAIN_MENU_CONFIRM", "MAIN_MENU_CONFIRM_DESTRUCTIVE", "MODAL_LAYOUT", "OPEN_URL_SUBCODE" },
            Array.Empty<string>());
}

/// <summary>
/// The vanilla members the m1 feature (<c>MainMenuConfirmFeature</c>) and <see cref="UixMainMenuConfirm.DestructiveHandlers"/> rely on
/// exist in the installed VintagestoryLib (VS 1.22.7). Loaded in a private load context like <see cref="MainMenuApiGuardTests"/>;
/// skipped when the game is not installed.
/// </summary>
public class UixMainMenuConfirmVanillaReflectionTests
{
    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static
        | BindingFlags.DeclaredOnly;

    private static readonly Lazy<Assembly> Game = new(() =>
        new MainMenuApiGuardTests.GameLoadContext(MainMenuApiGuardTests.GameDir).LoadFromAssemblyPath(MainMenuApiGuardTests.GameLibPath));

    private static Type GameType(string fullName)
    {
        Type? type = Game.Value.GetType(fullName, throwOnError: false);
        Assert.True(type is not null, $"{fullName} not found in {MainMenuApiGuardTests.GameLibPath}.");
        return type!;
    }

    [GameInstalledFact]
    public void GuiScreenConfirmAction_HasNineArgCtor_AndNoOwnOnScreenLoaded()
    {
        Type confirm = GameType(UixMainMenuConfirm.VanillaScreenTypeName);
        Type screenManager = GameType("Vintagestory.Client.ScreenManager");
        Type guiScreen = GameType("GuiScreen"); // global namespace in VintagestoryLib
        Type[] signature =
        {
            typeof(string), typeof(string), typeof(string), typeof(string), typeof(Action<bool>), screenManager, guiScreen, typeof(string),
            typeof(bool),
        };
        Assert.True(confirm.GetConstructor(Declared & ~BindingFlags.Static, null, signature, null) is not null,
            $"{confirm.FullName}(string, string, string, string, Action<bool>, ScreenManager, GuiScreen, string, bool) not found; ctors: "
            + string.Join("; ", confirm.GetConstructors(Declared).Select(c => string.Join(", ", c.GetParameters().Select(p => p.ParameterType.Name)))));
        Assert.True(guiScreen.IsAssignableFrom(confirm), $"{confirm.FullName} no longer derives from GuiScreen.");
        Assert.NotNull(guiScreen.GetMethod("OnScreenLoaded", Declared, null, Type.EmptyTypes, null));
        Assert.True(confirm.GetMethod("OnScreenLoaded", Declared, null, Type.EmptyTypes, null) is null,
            $"{confirm.FullName} declares its own OnScreenLoaded: the GuiScreen.OnScreenLoaded prefix would be bypassed.");
    }

    [GameInstalledFact]
    public void ScreenManager_RenderMainMenuParts_FloatBoundsBoolBool()
    {
        Type screenManager = GameType("Vintagestory.Client.ScreenManager");
        MethodInfo? parts = screenManager.GetMethod("RenderMainMenuParts", Declared, null,
            new[] { typeof(float), typeof(ElementBounds), typeof(bool), typeof(bool) }, null);
        Assert.True(parts is not null, "ScreenManager.RenderMainMenuParts(float, ElementBounds, bool, bool) not found.");
        Assert.False(parts!.IsStatic);
        Assert.Equal(typeof(void), parts.ReturnType);
    }

    [GameInstalledFact]
    public void DestructiveHandlers_EachExists_TakingOneBool()
    {
        var missing = new List<string>();
        foreach (string key in UixMainMenuConfirm.DestructiveHandlers.Keys)
        {
            int dot = key.LastIndexOf('.');
            Type? type = Game.Value.GetType(key[..dot], throwOnError: false);
            MethodInfo? method = type?.GetMethod(key[(dot + 1)..], Declared, null, new[] { typeof(bool) }, null);
            if (method is null || method.ReturnType != typeof(void))
            {
                missing.Add(key);
            }
        }
        Assert.True(missing.Count == 0, "Destructive answer handlers not found as void (bool) methods: " + string.Join(", ", missing));
    }
}
