namespace BladesOfTheDeccan.Core.Contracts;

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
)
{
    /// <summary>Gets the directional guard stability multiplier.</summary>
    public float BlockStability { get; init; } = 1.0f;

    /// <summary>Gets the weapon-specific parry timing window in seconds.</summary>
    public float ParryWindowSeconds { get; init; } = 0.18f;

    /// <summary>Gets the weapon's momentum damage scaling factor.</summary>
    public float MomentumDamageScale { get; init; } = 1.0f;

    /// <summary>Gets the weapon's momentum posture scaling factor.</summary>
    public float MomentumPostureScale { get; init; } = 1.0f;
}
