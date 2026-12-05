using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// The remembered sizes of resizable BetterUIX windows, keyed like vanilla's saved dialog positions (the composer's
/// <c>DialogName</c>, e.g. <c>"blockentityinventory" + block position</c>). Most recently set entries last; at most
/// <see cref="MaxEntries"/> are kept (the oldest are dropped). Stored as a JSON object <c>{ "key": [columns, visibleRows] }</c>;
/// <see cref="Parse"/> never throws (comments and trailing commas allowed, invalid entries skipped).
/// </summary>
public sealed class UixDialogSizeMemory
{
    /// <summary>The most entries kept.</summary>
    public const int MaxEntries = 256;

    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    private readonly List<KeyValuePair<string, UixGridSize>> entries = new();

    /// <summary>Number of remembered sizes.</summary>
    public int Count => entries.Count;

    /// <summary>The entries, oldest first.</summary>
    public IReadOnlyList<KeyValuePair<string, UixGridSize>> Entries => entries;

    /// <summary>The remembered size for <paramref name="key"/> (ordinal), if any.</summary>
    public bool TryGet(string? key, out UixGridSize size)
    {
        int index = IndexOf(key);
        size = index >= 0 ? entries[index].Value : default;
        return index >= 0;
    }

    /// <summary>
    /// Remembers <paramref name="size"/> (columns / rows below 1 are stored as 1) for <paramref name="key"/> and makes it
    /// the newest entry, dropping the oldest beyond <see cref="MaxEntries"/>. Returns whether the stored value changed
    /// (new key or different size). A null or empty key is ignored (false).
    /// </summary>
    public bool Set(string? key, UixGridSize size)
    {
        if (string.IsNullOrEmpty(key))
        {
            return false;
        }
        var value = new UixGridSize(Math.Max(1, size.Columns), Math.Max(1, size.VisibleRows));
        int index = IndexOf(key);
        bool changed = index < 0 || entries[index].Value != value;
        if (index >= 0)
        {
            entries.RemoveAt(index);
        }
        entries.Add(new KeyValuePair<string, UixGridSize>(key, value));
        while (entries.Count > MaxEntries)
        {
            entries.RemoveAt(0);
        }
        return changed;
    }

    /// <summary>Forgets the size of <paramref name="key"/>; returns whether there was one.</summary>
    public bool Remove(string? key)
    {
        int index = IndexOf(key);
        if (index < 0)
        {
            return false;
        }
        entries.RemoveAt(index);
        return true;
    }

    /// <summary>
    /// Reads a stored file: a JSON object whose values are <c>[columns, visibleRows]</c> arrays of positive integers.
    /// Null / blank / malformed JSON or a non-object root → empty; entries with another shape, non-integer or
    /// non-positive numbers are skipped; a repeated key keeps its last value; only the last <see cref="MaxEntries"/>
    /// entries are kept. Never throws.
    /// </summary>
    public static UixDialogSizeMemory Parse(string? json)
    {
        var memory = new UixDialogSizeMemory();
        if (string.IsNullOrWhiteSpace(json))
        {
            return memory;
        }
        try
        {
            using JsonDocument document = JsonDocument.Parse(json, DocumentOptions);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return memory;
            }
            foreach (JsonProperty property in document.RootElement.EnumerateObject())
            {
                if (TryRead(property.Value, out UixGridSize size))
                {
                    memory.Set(property.Name, size);
                }
            }
        }
        catch (JsonException)
        {
            return new UixDialogSizeMemory();
        }
        return memory;
    }

    /// <summary>Writes the entries (oldest first) as an indented JSON object that <see cref="Parse"/> reads back unchanged.</summary>
    public string Serialize()
    {
        var root = new JsonObject();
        foreach ((string key, UixGridSize size) in entries)
        {
            root[key] = new JsonArray(size.Columns, size.VisibleRows);
        }
        return root.ToJsonString(WriteOptions);
    }

    private static bool TryRead(JsonElement value, out UixGridSize size)
    {
        size = default;
        if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() != 2)
        {
            return false;
        }
        JsonElement columns = value[0];
        JsonElement rows = value[1];
        if (columns.ValueKind != JsonValueKind.Number || rows.ValueKind != JsonValueKind.Number
            || !columns.TryGetInt32(out int c) || !rows.TryGetInt32(out int r) || c < 1 || r < 1)
        {
            return false;
        }
        size = new UixGridSize(c, r);
        return true;
    }

    private int IndexOf(string? key)
    {
        if (key is null)
        {
            return -1;
        }
        for (int i = 0; i < entries.Count; i++)
        {
            if (string.Equals(entries[i].Key, key, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }
}
