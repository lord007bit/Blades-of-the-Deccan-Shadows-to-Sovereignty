namespace BladesOfTheDeccan.Core.Contracts;

/// <summary>Immutable enemy tuning data consumed by Core AI and combat rules.</summary>
/// <param name="Id">Stable enemy archetype identifier.</param>
/// <param name="MaxHealth">Maximum health before death.</param>
/// <param name="Damage">Base damage dealt by the archetype.</param>
/// <param name="DetectionRadiusMeters">Visual detection radius in meters.</param>
/// <param name="HearingRadiusMeters">Sound detection radius in meters.</param>
/// <param name="Aggression">Aggression multiplier used by guard behavior.</param>
public readonly record struct EnemyArchetypeContract(
    string Id,
    float MaxHealth,
    float Damage,
    float DetectionRadiusMeters,
    float HearingRadiusMeters,
    float Aggression
);
