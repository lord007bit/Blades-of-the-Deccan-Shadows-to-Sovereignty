namespace BladesOfTheDeccan.Core.Save;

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
