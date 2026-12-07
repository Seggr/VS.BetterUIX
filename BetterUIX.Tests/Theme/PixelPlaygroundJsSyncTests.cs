using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Rendering;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary>
/// Text-level C#/JS parity for the pixel-snapping helper (no Node): the flat <c>export const PIXEL = { ... };</c> block in
/// <c>playground/js/pixel.js</c> must hold exactly the public numeric consts of <see cref="UixPixel"/> (camelCase keys, equal
/// values), and every public static method of <see cref="UixPixel"/> (plus the stack accessors) must have an exported JS
/// function of the same camelCase name. The function bodies are not covered (no JS engine).
/// </summary>
public class PixelPlaygroundJsSyncTests
{
    private const string PixelJsRelativePath = "playground/js/pixel.js";
    private const string NumberPattern = @"-?[0-9]*\.?[0-9]+";

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "BetterUIX.sln")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        throw new InvalidOperationException($"Could not find BetterUIX.sln walking up from '{AppContext.BaseDirectory}'.");
    }

    private static string ReadPixelJs()
    {
        string path = Path.Combine(FindRepoRoot(), "playground", "js", "pixel.js");
        Assert.True(File.Exists(path), $"Missing {PixelJsRelativePath} at '{path}'.");
        return File.ReadAllText(path).Replace("\r\n", "\n");
    }

    private static string Pascal(string camel) => char.ToUpperInvariant(camel[0]) + camel[1..];

    private static string Camel(string pascal) => char.ToLowerInvariant(pascal[0]) + pascal[1..];

    /// <summary><c>key: number</c> pairs of the flat <c>export const PIXEL = { ... };</c> literal, comments stripped.</summary>
    private static List<KeyValuePair<string, string>> PixelEntries()
    {
        Match block = Regex.Match(ReadPixelJs(), @"(?m)^export\s+const\s+PIXEL\s*=\s*\{(?<body>[^{}]*)\}\s*;");
        Assert.True(block.Success, $"{PixelJsRelativePath}: could not find a flat object literal 'export const PIXEL = {{ ... }};'.");
        string body = Regex.Replace(block.Groups["body"].Value, @"/\*.*?\*/", "", RegexOptions.Singleline);
        body = Regex.Replace(body, @"//[^\n]*", "");
        var result = new List<KeyValuePair<string, string>>();
        foreach (string raw in body.Split(','))
        {
            string entry = raw.Trim();
            if (entry.Length == 0)
            {
                continue;
            }
            Match m = Regex.Match(entry, @"^(?<key>[A-Za-z_]\w*)\s*:\s*(?<value>" + NumberPattern + @")$");
            Assert.True(m.Success, $"{PixelJsRelativePath}: PIXEL entry '{entry}' is not a 'key: <number>' pair.");
            string key = m.Groups["key"].Value;
            Assert.True(result.All(e => e.Key != key), $"{PixelJsRelativePath}: PIXEL.{key} is given more than once.");
            result.Add(new KeyValuePair<string, string>(key, m.Groups["value"].Value));
        }
        Assert.True(result.Count > 0, $"{PixelJsRelativePath}: PIXEL is empty.");
        return result;
    }

    private static string[] ExportedFunctions()
        => Regex.Matches(ReadPixelJs(), @"(?m)^export\s+function\s+(?<name>[A-Za-z_]\w*)\s*\(")
            .Select(m => m.Groups["name"].Value).ToArray();

    [Fact]
    public void Pixel_MatchesUixPixelConsts()
    {
        Dictionary<string, FieldInfo> cs = typeof(UixPixel).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(float))
            .ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.True(cs.Count == 4,
            $"UixPixel has {cs.Count} public float consts [{string.Join(", ", cs.Keys)}], the sync table lists 4; update the table / PIXEL.");

        List<KeyValuePair<string, string>> js = PixelEntries();
        string[] jsKeys = js.Select(e => Pascal(e.Key)).OrderBy(k => k, StringComparer.Ordinal).ToArray();
        string[] csKeys = cs.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();
        Assert.True(jsKeys.SequenceEqual(csKeys),
            $"{PixelJsRelativePath}: PIXEL keys [{string.Join(", ", jsKeys)}] differ from the UixPixel consts [{string.Join(", ", csKeys)}].");

        foreach ((string key, string raw) in js)
        {
            float expected = (float)cs[Pascal(key)].GetRawConstantValue()!;
            Assert.True(float.Parse(raw, CultureInfo.InvariantCulture) == expected,
                $"{PixelJsRelativePath}: PIXEL.{key} = {raw} but UixPixel.{Pascal(key)} = {expected.ToString(CultureInfo.InvariantCulture)}.");
        }
    }

    [Fact]
    public void Pixel_ExportsEveryUixPixelFunction()
    {
        string[] csMethods = typeof(UixPixel).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Select(m => Camel(m.Name)).Distinct().ToArray();
        // UixPixelStack.Start / Total are ported as stackStart / stackTotal (the JS stack is a plain object).
        string[] expected = csMethods.Concat(new[] { "stackStart", "stackTotal" }).OrderBy(n => n, StringComparer.Ordinal).ToArray();
        Assert.Equal(
            new[] { "center", "centerUnscaled", "isAtRest", "line", "position", "roundHalfUp", "safeScale", "snap", "stack", "stackStart", "stackTotal", "strokeInset" },
            expected);

        string[] js = ExportedFunctions().OrderBy(n => n, StringComparer.Ordinal).ToArray();
        string[] missing = expected.Except(js).ToArray();
        string[] extra = js.Except(expected).ToArray();
        Assert.True(missing.Length == 0 && extra.Length == 0,
            $"{PixelJsRelativePath}: exported functions differ from UixPixel: missing in JS [{string.Join(", ", missing)}], " +
            $"not in C# [{string.Join(", ", extra)}].");
    }

    /// <summary>Body of <c>export function name(...) { ... }</c> (up to the closing brace at column 0), whitespace removed.</summary>
    private static string FunctionBody(string name)
    {
        Match m = Regex.Match(ReadPixelJs(), @"(?ms)^export\s+function\s+" + name + @"\s*\([^)]*\)\s*\{(?<body>.*?)^\}");
        Assert.True(m.Success, $"{PixelJsRelativePath}: could not find 'export function {name}(...) {{ ... }}'.");
        return Regex.Replace(m.Groups["body"].Value, @"\s+", "");
    }

    [Fact]
    public void PixelJs_RoundHalfUp_UsesExactFloorDifferenceForm()
    {
        string body = FunctionBody("roundHalfUp");
        Assert.DoesNotContain("Math.floor(v+0.5)", body);
        Assert.Contains("Math.floor(v)", body);
        Assert.Contains("v-r>=0.5", body);
        Assert.Contains("r+0", body); // turns -0 into +0 like the C#
    }

    [Fact]
    public void PixelJs_SafeScale_UsesMinScaleConst()
    {
        string body = FunctionBody("safeScale");
        Assert.Contains("PIXEL.minScale", body);
        Assert.Contains("PIXEL.fallbackScale", body);
        Assert.DoesNotContain(">0?", body); // the old 'raw > 0' guard
    }

    [Fact]
    public void PixelJs_MinScale_Is0_01()
    {
        KeyValuePair<string, string> entry = PixelEntries().Single(e => e.Key == "minScale");
        Assert.Equal(0.01, double.Parse(entry.Value, CultureInfo.InvariantCulture));
        Assert.Equal(0.01f, UixPixel.MinScale);
    }

    [Fact]
    public void PixelJs_HasNoUnsyncedConstBlocks()
    {
        string[] blocks = Regex.Matches(ReadPixelJs(), @"(?m)^export\s+const\s+(?<name>[A-Za-z_]\w*)\s*=")
            .Select(m => m.Groups["name"].Value).ToArray();
        Assert.Equal(new[] { "PIXEL" }, blocks);
    }
}
