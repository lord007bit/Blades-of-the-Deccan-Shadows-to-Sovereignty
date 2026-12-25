namespace BladesOfTheDeccan.Core.Save;

using System;

/// <summary>Semantic version shell for versioned JSON save data.</summary>
/// <param name="Major">Breaking save-format version.</param>
/// <param name="Minor">Backward-compatible save-format version.</param>
/// <param name="Patch">Non-breaking save-format revision.</param>
public readonly record struct SaveVersion(int Major, int Minor, int Patch)
{
    /// <summary>Gets the current save-format version.</summary>
    public static SaveVersion Current => new(1, 0, 0);

    /// <summary>Checks whether a save can be read by a target version.</summary>
    /// <param name="target">Target reader version.</param>
    /// <returns>True when the save major version matches and its minor/patch version is not newer.</returns>
    public bool IsCompatibleWith(SaveVersion target) =>
        Major == target.Major
        && (Minor < target.Minor || (Minor == target.Minor && Patch <= target.Patch));
}

/// <summary>Immutable envelope shell for a version and its JSON payload.</summary>
public sealed record SaveEnvelope
{
    /// <summary>Creates a save envelope.</summary>
    /// <param name="version">Save-format version.</param>
    /// <param name="payloadJson">JSON payload text.</param>
    public SaveEnvelope(SaveVersion version, string payloadJson)
    {
        Version = version;
        PayloadJson = payloadJson ?? throw new ArgumentNullException(nameof(payloadJson));
    }

    /// <summary>Gets the save-format version.</summary>
    public SaveVersion Version { get; }

    /// <summary>Gets the JSON payload text.</summary>
    public string PayloadJson { get; }
}

/// <summary>Contract for a future save-format migration adapter.</summary>
public interface ISaveMigrator
{
    /// <summary>Gets the source save version accepted by the migrator.</summary>
    SaveVersion SourceVersion { get; }

    /// <summary>Gets the target save version produced by the migrator.</summary>
    SaveVersion TargetVersion { get; }

    /// <summary>Migrates a JSON payload between save versions.</summary>
    /// <param name="payloadJson">Source JSON payload.</param>
    /// <returns>Migrated JSON payload.</returns>
    string Migrate(string payloadJson);
}
