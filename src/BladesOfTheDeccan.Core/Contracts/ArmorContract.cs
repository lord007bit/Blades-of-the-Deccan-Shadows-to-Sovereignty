namespace BladesOfTheDeccan.Core.Contracts;

/// <summary>Immutable armor/loadout tuning data consumed by Core rules.</summary>
/// <param name="Id">Stable armor identifier.</param>
/// <param name="DamageResistance">Fraction of incoming damage resisted.</param>
/// <param name="StealthNoiseMultiplier">Footstep/noise multiplier.</param>
/// <param name="MoveSpeedMultiplier">Movement-speed multiplier.</param>
public readonly record struct ArmorContract(
    string Id,
    float DamageResistance,
    float StealthNoiseMultiplier,
    float MoveSpeedMultiplier
);
