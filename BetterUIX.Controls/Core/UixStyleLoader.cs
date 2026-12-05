using System;
using System.Collections.Generic;

namespace BetterUIX.Controls.Core;

/// <summary>One style file's text and where it came from (a path, for messages).</summary>
public readonly record struct UixStyleSource(string Source, string Json);

/// <summary>A style that was registered: its name, source and whether it replaced an existing class.</summary>
public readonly record struct UixLoadedStyle(string Name, string Source, bool Replaced);

/// <summary>A source that was skipped, with the reason.</summary>
public readonly record struct UixStyleLoadError(string Source, string Message);

public sealed record UixStyleLoadResult(IReadOnlyList<UixLoadedStyle> Loaded, IReadOnlyList<UixStyleLoadError> Errors);

/// <summary>
/// Parses and registers a set of style documents (<see cref="UixVisualJson"/>) without ever throwing: invalid
/// documents are reported and skipped. Documents whose <c>base</c> is another document of the set are registered after
/// it whatever the input order (repeated passes until nothing more registers), even when a built-in class has the same
/// name; an unknown base, or a cycle, is reported. Sources are otherwise processed in input order, so for duplicate names the last one wins.
/// </summary>
public static class UixStyleLoader
{
    /// <summary>Registers into <see cref="UixStyleRegistry"/>.</summary>
    public static UixStyleLoadResult RegisterAll(IEnumerable<UixStyleSource> sources)
        => RegisterAll(sources, UixStyleRegistry.Register, name => UixStyleRegistry.TryGet(name, out _));

    /// <summary>
    /// Core of <see cref="RegisterAll(IEnumerable{UixStyleSource})"/> with injectable registration (for tests):
    /// <paramref name="register"/> registers a document (and may throw <see cref="KeyNotFoundException"/> for an unknown
    /// base); <paramref name="isRegistered"/> tells whether a class name exists.
    /// </summary>
    public static UixStyleLoadResult RegisterAll(
        IEnumerable<UixStyleSource> sources, Action<UixStyleDocument> register, Func<string, bool> isRegistered)
    {
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(register);
        ArgumentNullException.ThrowIfNull(isRegistered);

        var loaded = new List<UixLoadedStyle>();
        var errors = new List<UixStyleLoadError>();
        var pending = new List<(UixStyleSource Source, UixStyleDocument Document)>();

        foreach (UixStyleSource source in sources)
        {
            if (UixVisualJson.TryParse(source.Json, out UixStyleDocument? doc, out string? error) && doc is not null)
            {
                pending.Add((source, doc));
            }
            else
            {
                errors.Add(new UixStyleLoadError(source.Source, error ?? "unknown error"));
            }
        }

        bool progress = true;
        while (pending.Count > 0 && progress)
        {
            progress = false;
            for (int i = 0; i < pending.Count; i++)
            {
                (UixStyleSource source, UixStyleDocument doc) = pending[i];
                // Wait for a base that another pending document defines (even over a built-in of that name), unless the
                // document restyles itself.
                if (doc.Base is { } b && !string.Equals(b, doc.Name, StringComparison.OrdinalIgnoreCase)
                    && pending.Exists(p => !ReferenceEquals(p.Document, doc)
                        && string.Equals(p.Document.Name, b, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }
                pending.RemoveAt(i--);
                progress = true;
                bool replaced = isRegistered(doc.Name);
                try
                {
                    register(doc);
                    loaded.Add(new UixLoadedStyle(doc.Name, source.Source, replaced));
                }
                catch (Exception ex) when (ex is KeyNotFoundException or ArgumentException or InvalidOperationException)
                {
                    errors.Add(new UixStyleLoadError(source.Source, ex.Message));
                }
            }
        }
        foreach ((UixStyleSource source, UixStyleDocument doc) in pending)
        {
            errors.Add(new UixStyleLoadError(source.Source, $"Style '{doc.Name}': base style class '{doc.Base}' could not be "
                + "registered (a cycle between style files?)."));
        }
        return new UixStyleLoadResult(loaded, errors);
    }
}
