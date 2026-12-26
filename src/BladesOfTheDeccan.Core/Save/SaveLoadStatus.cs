namespace BladesOfTheDeccan.Core.Save;

/// <summary>Result category for versioned save loading.</summary>
public enum SaveLoadStatus
{
    /// <summary>The current schema was loaded.</summary>
    Loaded = 0,

    /// <summary>A migration hook produced the current schema.</summary>
    Migrated = 1,

    /// <summary>A default save was returned because the input was invalid.</summary>
    Fallback = 2,
}
