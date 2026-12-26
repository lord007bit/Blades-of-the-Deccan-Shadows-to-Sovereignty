namespace BladesOfTheDeccan.Core.Contracts;

/// <summary>Immutable difficulty tuning data consumed by Core rules.</summary>
/// <param name="Id">Stable difficulty preset identifier.</param>
/// <param name="ParryWindowSeconds">Timing window for a successful parry.</param>
/// <param name="EnemyAggression">Enemy aggression multiplier.</param>
/// <param name="DamageMultiplier">Damage multiplier applied to incoming attacks.</param>
public readonly record struct DifficultyPresetContract(
    string Id,
    float ParryWindowSeconds,
    float EnemyAggression,
    float DamageMultiplier
);
