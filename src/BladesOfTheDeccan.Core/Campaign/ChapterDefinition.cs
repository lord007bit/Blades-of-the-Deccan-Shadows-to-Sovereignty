namespace BladesOfTheDeccan.Core.Campaign;

using System;
using System.Collections.Generic;

/// <summary>Immutable chapter/era metadata slot used by mission preparation.</summary>
public sealed record ChapterDefinition
{
    /// <summary>Creates a chapter metadata slot.</summary>
    /// <param name="id">Stable chapter identifier.</param>
    /// <param name="chapterNumber">One-based chapter number.</param>
    /// <param name="eraId">Stable era identifier.</param>
    /// <param name="title">Human-readable chapter title.</param>
    /// <param name="entryRouteIds">Allowed entry-route identifiers.</param>
    /// <param name="isContentAvailable">Whether gameplay content is ready to launch.</param>
    /// <param name="isExpansionSlot">Whether this is a reserved expansion slot.</param>
    public ChapterDefinition(
        string id,
        int chapterNumber,
        string eraId,
        string title,
        IEnumerable<string> entryRouteIds,
        bool isContentAvailable = false,
        bool isExpansionSlot = true
    )
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("A chapter id is required.", nameof(id));
        }

        if (chapterNumber < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(chapterNumber));
        }

        Id = id;
        ChapterNumber = chapterNumber;
        EraId = string.IsNullOrWhiteSpace(eraId) ? throw new ArgumentException("An era id is required.", nameof(eraId)) : eraId;
        Title = string.IsNullOrWhiteSpace(title) ? throw new ArgumentException("A chapter title is required.", nameof(title)) : title;
        ArgumentNullException.ThrowIfNull(entryRouteIds);
        EntryRouteIds = new List<string>(entryRouteIds).AsReadOnly();
        IsContentAvailable = isContentAvailable;
        IsExpansionSlot = isExpansionSlot;
    }

    /// <summary>Gets the stable chapter identifier.</summary>
    public string Id { get; }

    /// <summary>Gets the one-based chapter number.</summary>
    public int ChapterNumber { get; }

    /// <summary>Gets the stable era identifier.</summary>
    public string EraId { get; }

    /// <summary>Gets the chapter title.</summary>
    public string Title { get; }

    /// <summary>Gets the allowed entry-route identifiers in deterministic order.</summary>
    public IReadOnlyList<string> EntryRouteIds { get; }

    /// <summary>Gets whether gameplay content is ready to launch.</summary>
    public bool IsContentAvailable { get; }

    /// <summary>Gets whether this is a reserved expansion slot.</summary>
    public bool IsExpansionSlot { get; }
}
