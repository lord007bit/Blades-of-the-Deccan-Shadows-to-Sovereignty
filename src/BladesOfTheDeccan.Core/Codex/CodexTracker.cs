namespace BladesOfTheDeccan.Core.Codex;

using System;
using System.Collections.Generic;

/// <summary>Deterministic Codex unlock and read-state tracker.</summary>
public sealed class CodexTracker
{
    private readonly CodexCatalog _catalog;
    private readonly bool[] _unlocked;
    private readonly bool[] _read;

    /// <summary>Creates a tracker and applies optional saved progress.</summary>
    /// <param name="catalog">Codex catalog.</param>
    /// <param name="progress">Optional saved progress entries.</param>
    public CodexTracker(CodexCatalog catalog, IEnumerable<CodexProgressEntry>? progress = null)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _unlocked = new bool[catalog.Entries.Length];
        _read = new bool[catalog.Entries.Length];
        for (int index = 0; index < _unlocked.Length; index++)
        {
            _unlocked[index] = catalog.Entries[index].IsInitiallyUnlocked;
        }

        if (progress is not null)
        {
            foreach (CodexProgressEntry entry in progress)
            {
                if (entry is null)
                {
                    continue;
                }

                int index = Find(entry.EntryId);
                if (index >= 0)
                {
                    _unlocked[index] = entry.IsUnlocked || _unlocked[index];
                    _read[index] = entry.IsRead && _unlocked[index];
                }
            }
        }
    }

    /// <summary>Gets the catalog used by this tracker.</summary>
    public CodexCatalog Catalog => _catalog;

    /// <summary>Unlocks an entry.</summary>
    /// <param name="entryId">Stable entry identifier.</param>
    /// <returns>True when a new unlock occurred.</returns>
    public bool Unlock(string entryId)
    {
        int index = Find(entryId);
        if (index < 0 || _unlocked[index])
        {
            return false;
        }

        _unlocked[index] = true;
        return true;
    }

    /// <summary>Marks an unlocked entry as read.</summary>
    /// <param name="entryId">Stable entry identifier.</param>
    /// <returns>True when the read state changed.</returns>
    public bool MarkRead(string entryId)
    {
        int index = Find(entryId);
        if (index < 0 || !_unlocked[index] || _read[index])
        {
            return false;
        }

        _read[index] = true;
        return true;
    }

    /// <summary>Checks whether an entry is unlocked.</summary>
    /// <param name="entryId">Stable entry identifier.</param>
    /// <returns>True when unlocked.</returns>
    public bool IsUnlocked(string entryId)
    {
        int index = Find(entryId);
        return index >= 0 && _unlocked[index];
    }

    /// <summary>Checks whether an entry has been read.</summary>
    /// <param name="entryId">Stable entry identifier.</param>
    /// <returns>True when read.</returns>
    public bool IsRead(string entryId)
    {
        int index = Find(entryId);
        return index >= 0 && _read[index];
    }

    /// <summary>Captures all progress for save serialization.</summary>
    /// <returns>Progress entries in catalog order.</returns>
    public CodexProgressEntry[] GetProgress()
    {
        var result = new CodexProgressEntry[_unlocked.Length];
        for (int index = 0; index < result.Length; index++)
        {
            result[index] = new CodexProgressEntry
            {
                EntryId = _catalog.Entries[index].Id,
                IsUnlocked = _unlocked[index],
                IsRead = _read[index],
            };
        }

        return result;
    }

    private int Find(string entryId)
    {
        if (entryId is null)
        {
            return -1;
        }

        for (int index = 0; index < _catalog.Entries.Length; index++)
        {
            if (string.Equals(_catalog.Entries[index].Id, entryId, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
    }
}
