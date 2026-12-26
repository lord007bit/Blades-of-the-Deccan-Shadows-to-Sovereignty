namespace BladesOfTheDeccan.Core.Combat;

using System.Runtime.InteropServices;

/// <summary>The result of an incoming attack resolved against the local defender.</summary>
/// <param name="Outcome">Defensive result category.</param>
/// <param name="HealthDamage">Health damage applied to the local defender.</param>
/// <param name="PostureDamage">Posture pressure applied to the local defender.</param>
/// <param name="AttackerPostureDamage">Posture damage reflected to the attacker after a parry.</param>
/// <param name="HitstopSeconds">Impact freeze requested by the resolution.</param>
/// <param name="Telegraph">Incoming attack presentation.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct CombatResolution(
    CombatOutcome Outcome,
    float HealthDamage,
    float PostureDamage,
    float AttackerPostureDamage,
    float HitstopSeconds,
    CombatTelegraph Telegraph
);
