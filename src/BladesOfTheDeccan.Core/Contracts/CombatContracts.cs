namespace BladesOfTheDeccan.Core.Contracts;

/// <summary>Directions supported by Mardani Khel attacks and blocks.</summary>
public enum CombatDirection
{
    /// <summary>No directional input.</summary>
    None = 0,

    /// <summary>A left-side attack or block.</summary>
    Left = 1,

    /// <summary>A right-side attack or block.</summary>
    Right = 2,

    /// <summary>An overhead attack or block.</summary>
    Overhead = 3,

    /// <summary>A thrust attack or block.</summary>
    Thrust = 4,
}

/// <summary>Immutable weapon statistics consumed by deterministic Core rules.</summary>
/// <param name="Id">Stable weapon identifier.</param>
/// <param name="Damage">Base damage per successful hit.</param>
/// <param name="ReachMeters">Weapon reach in meters.</param>
/// <param name="WindupSeconds">Windup duration in seconds.</param>
/// <param name="ActiveSeconds">Active hit-frame duration in seconds.</param>
/// <param name="RecoverySeconds">Recovery duration in seconds.</param>
/// <param name="PostureDamage">Posture damage inflicted by the weapon.</param>
public readonly record struct WeaponContract(
    string Id,
    float Damage,
    float ReachMeters,
    float WindupSeconds,
    float ActiveSeconds,
    float RecoverySeconds,
    float PostureDamage
);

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
