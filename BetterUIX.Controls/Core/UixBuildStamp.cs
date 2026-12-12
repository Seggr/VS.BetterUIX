using System;
using System.Reflection;

namespace BetterUIX.Controls.Core;

/// <summary>
/// The build stamp the BetterUIX mod assembly carries (<c>branch@shorthash</c>, <c>-dirty</c> appended when the working tree had
/// uncommitted changes, <c>unknown</c> when git was not available at build time), pure. BetterUIX.csproj's <c>BetterUixBuildStamp</c>
/// target writes it as <c>[assembly: AssemblyMetadata("BetterUIX.BuildStamp", ...)]</c>; the mod logs it at startup so a
/// client-main.log tells which build was loaded (two builds can share one zip name).
/// </summary>
public static class UixBuildStamp
{
    /// <summary>The <see cref="AssemblyMetadataAttribute"/> key; must match BetterUIX.csproj (deploy.ps1 reads it as well).</summary>
    public const string MetadataKey = "BetterUIX.BuildStamp";

    /// <summary>Shown when the assembly carries no stamp or an empty one.</summary>
    public const string Unknown = "unknown";

    /// <summary>The stamp of <paramref name="assembly"/>, or <see cref="Unknown"/> when it has none.</summary>
    public static string Read(Assembly? assembly)
    {
        if (assembly is null)
        {
            return Unknown;
        }
        foreach (AssemblyMetadataAttribute meta in assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
        {
            if (string.Equals(meta.Key, MetadataKey, StringComparison.Ordinal))
            {
                return Normalize(meta.Value);
            }
        }
        return Unknown;
    }

    /// <summary>The trimmed stamp, or <see cref="Unknown"/> when null or blank.</summary>
    public static string Normalize(string? stamp) => string.IsNullOrWhiteSpace(stamp) ? Unknown : stamp.Trim();

    /// <summary>
    /// <c>"&lt;name&gt; &lt;version&gt; (&lt;stamp&gt;)"</c>, e.g. <c>"BetterUIX 1.0.4 (main@6f15077)"</c>. A blank version reads <c>?</c>,
    /// a blank stamp <see cref="Unknown"/>.
    /// </summary>
    public static string Describe(string name, string? version, string? stamp)
    {
        string v = string.IsNullOrWhiteSpace(version) ? "?" : version.Trim();
        return $"{name} {v} ({Normalize(stamp)})";
    }
}
