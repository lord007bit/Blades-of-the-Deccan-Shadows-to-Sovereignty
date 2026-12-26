namespace BladesOfTheDeccan.Core.Save;

/// <summary>Save payload, recovery status, and optional diagnostic.</summary>
/// <param name="Data">Loaded or fallback campaign data.</param>
/// <param name="Status">Load, migration, or fallback status.</param>
/// <param name="Error">Diagnostic for fallback, otherwise null.</param>
public readonly record struct CampaignSaveLoadResult(
    CampaignSaveData Data,
    SaveLoadStatus Status,
    string? Error
)
{
    /// <summary>Gets whether the fallback payload was used.</summary>
    public bool UsedFallback => Status == SaveLoadStatus.Fallback;
}
