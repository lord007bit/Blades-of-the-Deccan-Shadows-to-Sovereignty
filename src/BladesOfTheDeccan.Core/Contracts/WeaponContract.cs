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
);
