namespace BladesOfTheDeccan.Core.Combat;

using BladesOfTheDeccan.Core.Contracts;

/// <summary>The result of an outgoing active-frame hit.</summary>
/// <param name="Outcome">Hit category.</param>
/// <param name="TargetId">Godot-independent target identifier supplied by the adapter.</param>
/// <param name="Damage">Health damage to apply to the target.</param>
/// <param name="PostureDamage">Posture damage to apply to the target.</param>
/// <param name="HitstopSeconds">Impact freeze requested by the hit.</param>
/// <param name="Direction">Attack direction.</param>
/// <param name="Momentum">Momentum used for this hit.</param>
public readonly record struct CombatHitResult(
    CombatOutcome Outcome,
    ulong TargetId,
    float Damage,
    float PostureDamage,
    float HitstopSeconds,
    CombatDirection Direction,
    float Momentum
);
