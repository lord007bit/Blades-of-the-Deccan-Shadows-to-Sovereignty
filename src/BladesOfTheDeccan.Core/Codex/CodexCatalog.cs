namespace BladesOfTheDeccan.Core.Codex;

using System;
using System.Collections.Generic;

/// <summary>Stable Historical Codex entry catalog.</summary>
public sealed class CodexCatalog
{
    private readonly HistoricalCodexEntry[] _entries;

    /// <summary>Creates a Codex catalog.</summary>
    /// <param name="entries">Catalog entries.</param>
    public CodexCatalog(IEnumerable<HistoricalCodexEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        _entries = new List<HistoricalCodexEntry>(entries).ToArray();
        Array.Sort(_entries, static (left, right) => string.CompareOrdinal(left.Id, right.Id));
        for (int index = 0; index < _entries.Length; index++)
        {
            if (_entries[index] is null)
            {
                throw new ArgumentException("A Codex entry cannot be null.", nameof(entries));
            }

            for (int other = 0; other < index; other++)
            {
                if (string.Equals(_entries[index].Id, _entries[other].Id, StringComparison.Ordinal))
                {
                    throw new ArgumentException("Codex identifiers must be unique.", nameof(entries));
                }
            }
        }
    }

    /// <summary>Gets entries in stable identifier order.</summary>
    public ReadOnlySpan<HistoricalCodexEntry> Entries => _entries;

    /// <summary>Finds an entry by stable identifier.</summary>
    /// <param name="entryId">Stable entry identifier.</param>
    /// <returns>The entry, or null when unknown.</returns>
    public HistoricalCodexEntry? Find(string entryId)
    {
        if (entryId is null)
        {
            return null;
        }

        foreach (HistoricalCodexEntry entry in _entries)
        {
            if (string.Equals(entry.Id, entryId, StringComparison.Ordinal))
            {
                return entry;
            }
        }

        return null;
    }

    /// <summary>Creates the initial historical catalog.</summary>
    /// <returns>Four plug-and-play Codex entries.</returns>
    public static CodexCatalog CreateDefaults() => new(
        new[]
        {
            new HistoricalCodexEntry("rajgad_foothills", "Rajgad Foothills", "Geography", "codex.rajgad_foothills", "ch01_torna_rajgad", true),
            new HistoricalCodexEntry("torna_fort", "Torna Fort", "Fortification", "codex.torna_fort", "ch01_torna_rajgad", true),
            new HistoricalCodexEntry("mavla_squad", "Mavla Squad", "Military", "codex.mavla_squad", "ch01_torna_rajgad"),
            new HistoricalCodexEntry("sinhagad", "Sinhagad", "Campaign", "codex.sinhagad", "ch07_sinhagad"),
        }
    );
}
