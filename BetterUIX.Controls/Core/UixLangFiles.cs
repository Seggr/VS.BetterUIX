using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using Vintagestory.API.Common;

namespace BetterUIX.Controls.Core;

/// <summary>
/// The texts of a mod's own lang files (<c>assets/&lt;domain&gt;/lang/&lt;language&gt;.json</c>), read from disk without the game: each
/// language once, when it is first asked for. For the main menu, where the game has not loaded the mod's files yet
/// (<see cref="UixLang.UseFiles"/>). Parsed like the game parses them. Never throws; a file that cannot be read is reported once and its
/// language has no texts. Thread-safe.
/// </summary>
public sealed class UixLangFiles
{
    private readonly ConcurrentDictionary<string, IReadOnlyDictionary<string, string>> languages = new(StringComparer.Ordinal);
    private readonly object gate = new();
    private readonly string prefix;
    private readonly Action<string>? warn;

    /// <param name="domain">The mod's asset domain (the prefix of its keys).</param>
    /// <param name="folder">The folder of the lang files; null when it is not known.</param>
    /// <param name="warn">Gets the one message per file (or for a missing folder) that could not be read.</param>
    public UixLangFiles(string domain, string? folder, Action<string>? warn = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(domain);
        prefix = domain + ":";
        Folder = folder;
        this.warn = warn;
    }

    /// <summary>The folder the files are read from.</summary>
    public string? Folder { get; }

    /// <summary>Whether <paramref name="key"/> belongs to the files' domain.</summary>
    public bool Owns(string? key) => key is not null && key.StartsWith(prefix, StringComparison.Ordinal);

    /// <summary>The unformatted text of <paramref name="key"/> (with its domain) in <paramref name="language"/>'s file, else null.</summary>
    public string? Get(string? language, string? key)
    {
        if (string.IsNullOrEmpty(language) || !Owns(key))
        {
            return null;
        }
        if (!languages.TryGetValue(language, out IReadOnlyDictionary<string, string>? texts))
        {
            lock (gate)
            {
                if (!languages.TryGetValue(language, out texts))
                {
                    languages[language] = texts = Read(language);
                }
            }
        }
        return texts.TryGetValue(key!, out string? text) ? text : null;
    }

    private IReadOnlyDictionary<string, string> Read(string language)
    {
        var texts = new Dictionary<string, string>(StringComparer.Ordinal);
        try
        {
            if (!Directory.Exists(Folder))
            {
                // One message, not one per language.
                if (languages.IsEmpty)
                {
                    Warn("The lang folder was not found (" + (Folder ?? "no folder") + "); texts the game has not loaded yet stay English.");
                }
                return texts;
            }
            // The game's language codes are its file names; a language without a file has no texts of ours.
            string path = Path.Combine(Folder, Path.GetFileName(language) + ".json");
            if (File.Exists(path))
            {
                // The parser of the game's TranslationService (comments, trailing commas, the last one of a double key).
                foreach ((string key, string? text) in JsonUtil.FromString<Dictionary<string, string?>>(File.ReadAllText(path)) ?? new())
                {
                    if (text is not null)
                    {
                        texts[key.Contains(':') ? key : prefix + key] = text;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            texts.Clear();
            Warn("The lang file of '" + language + "' could not be read; its texts stay English on the main menu: " + ex.Message);
        }
        return texts;
    }

    private void Warn(string message)
    {
        try
        {
            warn?.Invoke(message);
        }
        catch (Exception)
        {
            // A failing log must not break the text lookup.
        }
    }
}
