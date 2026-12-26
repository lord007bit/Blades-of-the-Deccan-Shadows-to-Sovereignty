namespace BladesOfTheDeccan.Core.Combat;

using System.Runtime.InteropServices;

/// <summary>Engine-independent tuning for defensive and impact rules.</summary>
/// <param name="MaxHealth">Health at the start of a duel.</param>
/// <param name="MaxPosture">Posture pressure that causes a break.</param>
/// <param name="ParryWindowSeconds">Default successful parry timing window.</param>
/// <param name="BlockDamageMultiplier">Fraction of damage passed through a block.</param>
/// <param name="BlockPostureMultiplier">Posture pressure multiplier for blocked hits.</param>
/// <param name="PostureBreakSeconds">Exposure duration after a posture break.</param>
/// <param name="HitstopSeconds">Default impact freeze duration.</param>
/// <param name="ParryHitstopSeconds">Impact freeze duration after a parry.</param>
/// <param name="MomentumRampSeconds">Time to reach full forward momentum.</param>
/// <param name="MomentumDecaySeconds">Time to shed momentum at rest.</param>
/// <param name="MaxMomentumDamageBonus">Maximum damage bonus at full momentum.</param>
/// <param name="MaxMomentumPostureBonus">Maximum posture bonus at full momentum.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct CombatTuning(
    float MaxHealth,
    float MaxPosture,
    float ParryWindowSeconds,
    float BlockDamageMultiplier,
    float BlockPostureMultiplier,
    float PostureBreakSeconds,
    float HitstopSeconds,
    float ParryHitstopSeconds,
    float MomentumRampSeconds,
    float MomentumDecaySeconds,
    float MaxMomentumDamageBonus,
    float MaxMomentumPostureBonus
)
{
    /// <summary>Gets the balanced sparring defaults.</summary>
    public static CombatTuning Default => new(
        100.0f,
        100.0f,
        0.18f,
        0.20f,
        1.0f,
        1.50f,
        0.08f,
        0.12f,
        0.35f,
        0.50f,
        0.50f,
        0.35f
    );
}
