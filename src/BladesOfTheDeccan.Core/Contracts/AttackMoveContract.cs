namespace BladesOfTheDeccan.Core.Contracts;

/// <summary>Immutable attack-move modifiers consumed by Core combat rules.</summary>
/// <param name="Id">Stable attack-move identifier.</param>
/// <param name="Direction">Directional attack or block family.</param>
/// <param name="DamageMultiplier">Multiplier applied to weapon damage.</param>
/// <param name="PostureMultiplier">Multiplier applied to posture damage.</param>
/// <param name="IsParryable">Whether a correctly timed parry can negate the move.</param>
/// <param name="IsBlockable">Whether a matching directional block can negate the move.</param>
public readonly record struct AttackMoveContract(
    string Id,
    CombatDirection Direction,
    float DamageMultiplier,
    float PostureMultiplier,
    bool IsParryable,
    bool IsBlockable
);
