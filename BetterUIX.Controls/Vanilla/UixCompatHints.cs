using System;
using System.Collections.Generic;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// User-facing hints about yield mode (pure, testable): the config error for a switch with an invalid value (explaining a yield-mode
/// word), the "how to apply it
/// anyway" hint of a yield line and the note when another mod's prefix skipped a window BetterUIX replaces. Switch keys stay strictly
/// true / false; a mode word there is only explained, never accepted (the mode belongs in <c>CompatModes</c>).
/// </summary>
public static class UixCompatHints
{
    /// <summary>The vanilla UI config file the hints point at (<c>ModConfig/betteruix-vanilla.json</c>).</summary>
    public const string VanillaConfigFileName = "betteruix-vanilla.json";

    /// <summary>The longest offending value <see cref="SwitchValueError"/> quotes; longer ones are cut and end in "...".</summary>
    public const int MaxShownValueLength = 40;

    /// <summary>
    /// The error for switch <paramref name="key"/> holding an invalid value (anything but JSON true / false or the lenient "true" /
    /// "false" strings; the default <paramref name="fallback"/> is used, the mod still loads). <paramref name="stringValue"/>: the value
    /// when it is a JSON string, else null. <paramref name="rawValue"/>: the value as written in the file (JSON text, e.g.
    /// <c>"Force"</c> with its quotes, <c>1</c>, <c>null</c>); line breaks and tabs become spaces and it is cut to
    /// <see cref="MaxShownValueLength"/> characters. Always starts with
    /// <c>"&lt;key&gt;" must be true or false (got &lt;rawValue&gt;); using the default (&lt;fallback&gt;).</c>; a yield-mode word
    /// (Auto / Force / Off, <see cref="UixCompatClassifier.TryParseMode"/>) adds an explanation with the exact replacement.
    /// </summary>
    public static string SwitchValueError(string key, string? stringValue, string? rawValue, bool fallback)
    {
        string fb = fallback ? "true" : "false";
        string head = $"\"{key}\" must be true or false (got {ShownValue(rawValue)}); using the default ({fb}).";
        if (!UixCompatClassifier.TryParseMode(stringValue, out UixCompatMode mode))
        {
            return head;
        }
        head += " Switches take no yield mode";
        string? modeKey = UixCompatFeatures.CanonicalModeKey(key);
        return mode switch
        {
            UixCompatMode.Off => $"{head}; to turn it off, set \"{key}\": false.",
            UixCompatMode.Force when modeKey is not null =>
                $"{head}; to always apply it, set \"{key}\": true and \"{UixVanillaUiConfigJson.CompatModesKey}\": {{ \"{modeKey}\": \"Force\" }}.",
            UixCompatMode.Force => $"{head}; to apply it, set \"{key}\": true (it has no yield mode).",
            _ when modeKey is not null => $"{head}; to apply it with the default yield mode (Auto), set \"{key}\": true.",
            _ => $"{head}; to apply it, set \"{key}\": true.",
        };
    }

    private static string ShownValue(string? rawValue)
    {
        if (string.IsNullOrEmpty(rawValue))
        {
            return "nothing";
        }
        string flat = rawValue.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ').Trim();
        return flat.Length <= MaxShownValueLength ? flat : flat.Substring(0, MaxShownValueLength) + "...";
    }

    /// <summary>
    /// How to apply a yielded feature anyway, naming it and the nested form:
    /// <c>to apply it anyway, add "CompatModes": { "&lt;feature&gt;": "Force" } to &lt;fileName&gt;</c> (no trailing period; known ids are
    /// spelled as declared).
    /// </summary>
    public static string YieldHint(string feature, string fileName = VanillaConfigFileName)
    {
        string id = UixCompatFeatures.Canonical(feature) ?? (feature ?? string.Empty).Trim();
        return $"to apply it anyway, add \"{UixVanillaUiConfigJson.CompatModesKey}\": {{ \"{id}\": \"Force\" }} to {fileName}";
    }

    /// <summary>
    /// The prefix owners other than BetterUIX (<see cref="UixCompatClassifier.OwnHarmonyId"/>, case-insensitive): trimmed, distinct
    /// (ordinal), first-seen order; blanks become <see cref="UixBypassedHooks.UnknownOwner"/>.
    /// </summary>
    public static IReadOnlyList<string> ForeignOwners(IEnumerable<string?>? owners)
    {
        var result = new List<string>();
        foreach (string? owner in owners ?? Array.Empty<string?>())
        {
            string id = string.IsNullOrWhiteSpace(owner) ? UixBypassedHooks.UnknownOwner : owner.Trim();
            if (string.Equals(id, UixCompatClassifier.OwnHarmonyId, StringComparison.OrdinalIgnoreCase) || result.Contains(id))
            {
                continue;
            }
            result.Add(id);
        }
        return result;
    }

    /// <summary>
    /// The note when another mod's prefix skipped <paramref name="target"/> (<c>Type.Method</c>) before BetterUIX's replacing prefix
    /// ran: <c>&lt;feature&gt;: another mod's prefix (&lt;owners&gt;) skipped &lt;target&gt;; BetterUIX cannot replace this window.</c>
    /// Owners as <see cref="ForeignOwners"/>; with none left the parenthesis is omitted.
    /// </summary>
    public static string ForeignPrefixSkipped(string feature, string target, IEnumerable<string?>? owners)
    {
        IReadOnlyList<string> foreign = ForeignOwners(owners);
        string who = foreign.Count == 0 ? "another mod's prefix" : $"another mod's prefix ({string.Join(", ", foreign)})";
        return $"{feature}: {who} skipped {target}; BetterUIX cannot replace this window.";
    }
}
