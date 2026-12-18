using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Tests.Theme;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The <c>betteruix:title-bar-reserve</c> query wiring, checked in the mod's source (the test project does not load the mod assembly):
/// <c>VanillaUiHost.Start</c> always registers it (also with the inline switch off, so callers can tell "BetterUIX, 0" from "no BetterUIX"),
/// and the handler answers only for the current host and only on the main thread (it measures text with Cairo).
/// </summary>
public class TitleBarReserveSourceTests
{
    private static string Source(params string[] parts)
    {
        string path = Path.Combine(new[] { MainMenuPlaygroundJsSyncTests.FindRepoRoot() }.Concat(parts).ToArray());
        Assert.True(File.Exists(path), $"Missing {string.Join('/', parts)} at '{path}'.");
        return File.ReadAllText(path).Replace("\r\n", "\n");
    }

    /// <summary>The source with <c>//</c> line comments removed.</summary>
    private static string Code(params string[] parts) => Regex.Replace(Source(parts), @"//[^\n]*", "");

    /// <summary>The body of method <paramref name="name"/> (from its signature to the closing brace at the method's indent).</summary>
    private static string MethodBody(string source, string name)
    {
        Match m = Regex.Match(source,
            @"(?ms)^(?<indent>[ ]+)(public|private|internal)\s+static\s+\w+\s+" + name + @"\([^)]*\)\s*\n\k<indent>\{(?<body>.*?)^\k<indent>\}");
        Assert.True(m.Success, $"method {name} not found.");
        return m.Groups["body"].Value;
    }

    [Fact]
    public void Host_RegistersTheReserveQuery_Unconditionally()
    {
        string start = MethodBody(Code("BetterUIX", "Vanilla", "VanillaUiHost.cs"), "Start");
        MatchCollection calls = Regex.Matches(start, @"TitleBarMovablePatch\.RegisterReserveQuery\(\s*host\s*\)\s*;");
        Assert.Single(calls);

        // Not nested in the config gate of the switch patch: the statement sits at the same indent as that 'if'.
        Match gate = Regex.Match(start, @"(?m)^(?<indent>[ ]+)if\s*\(\s*config\.ReplaceTitleBarMovableMenu\s*\)");
        Assert.True(gate.Success, "the ReplaceTitleBarMovableMenu gate was not found.");
        Match reg = Regex.Match(start, @"(?m)^(?<indent>[ ]+)TitleBarMovablePatch\.RegisterReserveQuery\(");
        Assert.Equal(gate.Groups["indent"].Value, reg.Groups["indent"].Value);
        Assert.True(gate.Index < reg.Index, "the query should be registered after the switch patch is tried.");
    }

    [Fact]
    public void Register_ListensOnTheTitleBarReserveEvent()
    {
        string body = MethodBody(Code("BetterUIX", "Vanilla", "TitleBarMovablePatch.cs"), "RegisterReserveQuery");
        Assert.Contains("RegisterEventBusListener", body);
        Assert.Contains("BetterUixEvents.TitleBarReserve", body);
        Assert.Contains("OnReserveQuery(host", body);
    }

    [Fact]
    public void OnReserveQuery_CurrentHostOnly_MainThreadOnly_BeforeMeasuring()
    {
        string body = MethodBody(Code("BetterUIX", "Vanilla", "TitleBarMovablePatch.cs"), "OnReserveQuery");

        Match current = Regex.Match(body, @"ReferenceEquals\(\s*VanillaUiHost\.Current\s*,\s*host\s*\)");
        Assert.True(current.Success, "OnReserveQuery does not check VanillaUiHost.Current.");

        Match thread = Regex.Match(body,
            @"if\s*\(\s*Environment\.CurrentManagedThreadId\s*!=\s*RuntimeEnv\.MainThreadId\s*\)\s*\{\s*UixApiEventCodec\.WriteResult\(\s*tree\s*,\s*null\s*,\s*BetterUixEvents\.ErrorNotReady\s*\)\s*;\s*return\s*;");
        Assert.True(thread.Success, "OnReserveQuery has no main-thread guard writing ErrorNotReady and returning.");

        int write = body.IndexOf("UixApiEventCodec.WriteTitleBarReserve(", System.StringComparison.Ordinal);
        Assert.True(write > 0, "OnReserveQuery does not write the reserve.");
        Assert.True(current.Index < thread.Index && thread.Index < write, "host check, then thread guard, then the reply.");
        Assert.Contains("catch (Exception", body); // a failing handler never throws into the event bus
    }

    [Fact]
    public void Reserve_ZeroUnlessTheSwitchIsActive_AndUnscaledBack()
    {
        string body = MethodBody(Code("BetterUIX", "Vanilla", "TitleBarMovablePatch.cs"), "Reserve");
        Assert.Contains("ReplaceTitleBarMovableMenu", body);
        Assert.Contains("AppliedPatches.Contains(Name)", body);
        Assert.Matches(@"return\s+0f\s*;", body);
        Assert.Matches(@"UixTitleBarMovableLayout\.RightReserve\([^;]*\)\s*/\s*s\s*;", body);
    }
}
