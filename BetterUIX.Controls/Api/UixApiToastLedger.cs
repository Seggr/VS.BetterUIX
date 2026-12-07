using System;
using System.Collections.Generic;

namespace BetterUIX.Api;

/// <summary>One API toast: its public id, owner, optional group and the on-screen toast id (0 while the show is still queued).</summary>
public sealed record UixApiToastRecord(int ApiId, string ModId, string? Group, int StackId);

/// <summary>
/// Pure, thread-safe bookkeeping of API toasts: public ids are reserved up front (so a call from any thread can return its id
/// before the toast exists), every toast belongs to one mod (a mod can only dismiss its own), and a (mod, group) pair maps to
/// one id so a repeated group toast replaces the existing one instead of stacking. Mod ids and groups compare ordinally (mod ids
/// are normalised by the caller; groups are case-sensitive).
/// </summary>
public sealed class UixApiToastLedger
{
    private readonly Dictionary<int, UixApiToastRecord> records = new();
    private readonly object gate = new();
    private int nextId = 1;

    /// <summary>Records currently tracked.</summary>
    public int Count
    {
        get
        {
            lock (gate)
            {
                return records.Count;
            }
        }
    }

    /// <summary>
    /// Reserves an id for a toast of <paramref name="modId"/>. With a <paramref name="group"/> that already has a record, returns
    /// that record's id and sets <paramref name="existing"/> (the caller replaces the toast in place); otherwise a new id.
    /// </summary>
    public int Reserve(string modId, string? group, out bool existing)
    {
        ArgumentNullException.ThrowIfNull(modId);
        lock (gate)
        {
            if (group is not null)
            {
                foreach (UixApiToastRecord r in records.Values)
                {
                    if (r.Group is not null && string.Equals(r.ModId, modId, StringComparison.Ordinal)
                        && string.Equals(r.Group, group, StringComparison.Ordinal))
                    {
                        existing = true;
                        return r.ApiId;
                    }
                }
            }
            existing = false;
            int id = nextId++;
            if (nextId <= 0)
            {
                nextId = 1;
            }
            records[id] = new UixApiToastRecord(id, modId, group, 0);
            return id;
        }
    }

    /// <summary>The record of <paramref name="apiId"/>, or null when unknown (dismissed or pruned).</summary>
    public UixApiToastRecord? Get(int apiId)
    {
        lock (gate)
        {
            return records.TryGetValue(apiId, out UixApiToastRecord? r) ? r : null;
        }
    }

    /// <summary>Sets the on-screen id of <paramref name="apiId"/>; false when the record is gone (dismissed meanwhile).</summary>
    public bool Bind(int apiId, int stackId)
    {
        lock (gate)
        {
            if (!records.TryGetValue(apiId, out UixApiToastRecord? r))
            {
                return false;
            }
            records[apiId] = r with { StackId = stackId };
            return true;
        }
    }

    /// <summary>
    /// Removes <paramref name="apiId"/> when it belongs to <paramref name="modId"/>; returns false (and changes nothing) for an unknown
    /// id or another mod's toast. <paramref name="stackId"/> is the on-screen id to dismiss (0 while the show is still queued: the
    /// queued show then finds no record and does nothing).
    /// </summary>
    public bool TryRemove(string modId, int apiId, out int stackId)
    {
        lock (gate)
        {
            stackId = 0;
            if (!records.TryGetValue(apiId, out UixApiToastRecord? r) || !string.Equals(r.ModId, modId, StringComparison.Ordinal))
            {
                return false;
            }
            records.Remove(apiId);
            stackId = r.StackId;
            return true;
        }
    }

    /// <summary>Removes the toasts of <paramref name="modId"/> in <paramref name="group"/>; returns their on-screen ids (0 = queued).</summary>
    public IReadOnlyList<int> RemoveGroup(string modId, string group) => RemoveWhere(r =>
        string.Equals(r.ModId, modId, StringComparison.Ordinal) && string.Equals(r.Group, group, StringComparison.Ordinal));

    /// <summary>Removes every toast of <paramref name="modId"/>; returns their on-screen ids (0 = queued).</summary>
    public IReadOnlyList<int> RemoveMod(string modId) => RemoveWhere(r => string.Equals(r.ModId, modId, StringComparison.Ordinal));

    /// <summary>
    /// Drops bound records whose toast is no longer on screen (<paramref name="isAlive"/> false for their on-screen id), except
    /// <paramref name="keepApiId"/>. Queued records (on-screen id 0) are kept. Returns how many were dropped.
    /// </summary>
    public int Prune(Func<int, bool> isAlive, int keepApiId = 0)
    {
        ArgumentNullException.ThrowIfNull(isAlive);
        var dead = new List<int>();
        lock (gate)
        {
            foreach (UixApiToastRecord r in records.Values)
            {
                if (r.ApiId != keepApiId && r.StackId != 0 && !isAlive(r.StackId))
                {
                    dead.Add(r.ApiId);
                }
            }
            foreach (int id in dead)
            {
                records.Remove(id);
            }
        }
        return dead.Count;
    }

    /// <summary>Forgets every record (session end). Ids keep counting up.</summary>
    public void Clear()
    {
        lock (gate)
        {
            records.Clear();
        }
    }

    private IReadOnlyList<int> RemoveWhere(Func<UixApiToastRecord, bool> match)
    {
        var removed = new List<int>();
        lock (gate)
        {
            var ids = new List<int>();
            foreach (UixApiToastRecord r in records.Values)
            {
                if (match(r))
                {
                    ids.Add(r.ApiId);
                    removed.Add(r.StackId);
                }
            }
            foreach (int id in ids)
            {
                records.Remove(id);
            }
        }
        return removed;
    }
}
