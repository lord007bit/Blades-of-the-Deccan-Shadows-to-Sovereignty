namespace BladesOfTheDeccan.Core.Save;

using BladesOfTheDeccan.Core.Campaign;

/// <summary>Serializable replay-medal award for one mission.</summary>
public sealed record ReplayMedalRecord
{
    /// <summary>Gets or initializes the stable mission identifier.</summary>
    public string MissionId { get; init; } = string.Empty;

    /// <summary>Gets or initializes the awarded medal.</summary>
    public ReplayMedal Medal { get; init; }
}
