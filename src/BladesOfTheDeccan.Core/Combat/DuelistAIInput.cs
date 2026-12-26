namespace BladesOfTheDeccan.Core.Combat;

using System.Numerics;
using System.Runtime.InteropServices;

/// <summary>Immutable per-frame information used by deterministic duelist AI.</summary>
/// <param name="DuelistId">Stable engine-independent duelist identifier.</param>
/// <param name="Self">Current duelist combat snapshot.</param>
/// <param name="Target">Current target combat snapshot.</param>
/// <param name="TowardTarget">Normalized planar direction toward the target.</param>
/// <param name="DistanceMeters">Planar distance to the target.</param>
/// <param name="DeltaSeconds">Elapsed simulation time.</param>
/// <param name="HasTarget">Whether a valid target exists.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct DuelistAIInput(
    ulong DuelistId,
    CombatSnapshot Self,
    CombatSnapshot Target,
    Vector2 TowardTarget,
    float DistanceMeters,
    float DeltaSeconds,
    bool HasTarget
);
