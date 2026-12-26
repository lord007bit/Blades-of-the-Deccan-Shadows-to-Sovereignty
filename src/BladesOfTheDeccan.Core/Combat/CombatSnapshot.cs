namespace BladesOfTheDeccan.Core.Combat;

using System.Runtime.InteropServices;
using BladesOfTheDeccan.Core.Contracts;

/// <summary>A value-type snapshot suitable for UI and telemetry without allocation.</summary>
/// <param name="Phase">Current combat phase.</param>
/// <param name="Direction">Current attack or guard direction.</param>
/// <param name="PhaseRemainingSeconds">Time left in the current phase.</param>
/// <param name="Health">Current health.</param>
/// <param name="Posture">Current posture pressure.</param>
/// <param name="MaxPosture">Posture required for a break.</param>
/// <param name="Momentum">Normalized footwork momentum.</param>
/// <param name="IsBlocking">Whether a manual guard is held.</param>
/// <param name="StreamlinedGuard">Whether directional guarding is replaced by timing parries.</param>
/// <param name="HitstopRemainingSeconds">Remaining impact freeze time.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct CombatSnapshot(
    CombatPhase Phase,
    CombatDirection Direction,
    float PhaseRemainingSeconds,
    float Health,
    float Posture,
    float MaxPosture,
    float Momentum,
    bool IsBlocking,
    bool StreamlinedGuard,
    float HitstopRemainingSeconds
);
