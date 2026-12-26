namespace BladesOfTheDeccan.Core.Contracts;

/// <summary>Immutable squad-unit tuning data consumed by Core squad rules.</summary>
/// <param name="Id">Stable squad-unit identifier.</param>
/// <param name="MaxCount">Maximum number of units in the formation.</param>
/// <param name="MoveSpeedMetersPerSecond">Formation movement speed in meters per second.</param>
/// <param name="NoiseRadiusMeters">Sound radius emitted by the formation.</param>
public readonly record struct SquadUnitContract(
    string Id,
    int MaxCount,
    float MoveSpeedMetersPerSecond,
    float NoiseRadiusMeters
);
