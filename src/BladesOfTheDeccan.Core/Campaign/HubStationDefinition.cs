namespace BladesOfTheDeccan.Core.Campaign;

/// <summary>Metadata for one interactive War Camp station.</summary>
/// <param name="Id">Stable station identifier.</param>
/// <param name="DisplayName">Human-readable station name.</param>
/// <param name="AssetPath">Repository-relative lean GLB asset path.</param>
public readonly record struct HubStationDefinition(string Id, string DisplayName, string AssetPath);
