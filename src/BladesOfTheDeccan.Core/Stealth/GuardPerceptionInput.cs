namespace BladesOfTheDeccan.Core.Stealth;

using System.Numerics;
using System.Runtime.InteropServices;

/// <summary>Frame input for one guard perception update.</summary>
/// <param name="TargetId">Stable target identifier.</param>
/// <param name="TargetPosition">Current target position in world metres.</param>
/// <param name="TargetExposure">Analytical target exposure from zero through one.</param>
/// <param name="DeltaSeconds">Elapsed simulation time.</param>
/// <param name="HasTarget">Whether a target is currently available.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct GuardPerceptionInput(
    int TargetId,
    Vector3 TargetPosition,
    float TargetExposure,
    float DeltaSeconds,
    bool HasTarget
);
