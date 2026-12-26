namespace BladesOfTheDeccan.Core.Codex;

using System;

/// <summary>Immutable Historical Codex catalog entry.</summary>
public sealed record HistoricalCodexEntry
{
    /// <summary>Creates a Codex entry.</summary>
    /// <param name="id">Stable entry identifier.</param>
    /// <param name="title">Human-readable title.</param>
    /// <param name="category">Historical category.</param>
    /// <param name="bodyLocalizationKey">Body localization key.</param>
    /// <param name="unlockChapterId">Chapter that unlocks the entry.</param>
    /// <param name="isInitiallyUnlocked">Whether the entry starts unlocked.</param>
    public HistoricalCodexEntry(
        string id,
        string title,
        string category,
        string bodyLocalizationKey,
        string unlockChapterId,
        bool isInitiallyUnlocked = false
    )
    {
        Id = string.IsNullOrWhiteSpace(id) ? throw new ArgumentException("A Codex id is required.", nameof(id)) : id;
        Title = string.IsNullOrWhiteSpace(title) ? throw new ArgumentException("A Codex title is required.", nameof(title)) : title;
        Category = string.IsNullOrWhiteSpace(category) ? throw new ArgumentException("A Codex category is required.", nameof(category)) : category;
        BodyLocalizationKey = string.IsNullOrWhiteSpace(bodyLocalizationKey) ? throw new ArgumentException("A Codex body key is required.", nameof(bodyLocalizationKey)) : bodyLocalizationKey;
        UnlockChapterId = string.IsNullOrWhiteSpace(unlockChapterId) ? throw new ArgumentException("An unlock chapter is required.", nameof(unlockChapterId)) : unlockChapterId;
        IsInitiallyUnlocked = isInitiallyUnlocked;
    }

    /// <summary>Gets the stable entry identifier.</summary>
    public string Id { get; }

    /// <summary>Gets the entry title.</summary>
    public string Title { get; }

    /// <summary>Gets the historical category.</summary>
    public string Category { get; }

    /// <summary>Gets the body localization key.</summary>
    public string BodyLocalizationKey { get; }

    /// <summary>Gets the chapter that unlocks the entry.</summary>
    public string UnlockChapterId { get; }

    /// <summary>Gets whether the entry starts unlocked.</summary>
    public bool IsInitiallyUnlocked { get; }
}
