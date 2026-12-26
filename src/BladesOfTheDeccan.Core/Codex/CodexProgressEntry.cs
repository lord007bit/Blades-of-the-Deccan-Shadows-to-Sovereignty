namespace BladesOfTheDeccan.Core.Codex;

/// <summary>Serializable Codex unlock and read state.</summary>
public sealed record CodexProgressEntry
{
    /// <summary>Gets or initializes the stable Codex entry identifier.</summary>
    public string EntryId { get; init; } = string.Empty;

    /// <summary>Gets or initializes whether the entry is unlocked.</summary>
    public bool IsUnlocked { get; init; }

    /// <summary>Gets or initializes whether the entry has been read.</summary>
    public bool IsRead { get; init; }
}
