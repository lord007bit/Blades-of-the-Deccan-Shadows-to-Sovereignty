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
)
{
    /// <summary>Gets the windup duration in seconds.</summary>
    public float WindupSeconds { get; init; } = 0.20f;

    /// <summary>Gets the active hit-frame duration in seconds.</summary>
    public float ActiveSeconds { get; init; } = 0.10f;

    /// <summary>Gets the recovery duration in seconds.</summary>
    public float RecoverySeconds { get; init; } = 0.30f;

    /// <summary>Gets the impact hitstop duration in seconds.</summary>
    public float HitstopSeconds { get; init; } = 0.08f;

    /// <summary>Gets whether this resource describes a directional guard rather than an attack.</summary>
    public bool IsBlock { get; init; }
}
