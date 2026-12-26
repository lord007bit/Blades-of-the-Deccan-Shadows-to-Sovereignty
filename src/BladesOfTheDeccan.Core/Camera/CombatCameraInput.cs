namespace BladesOfTheDeccan.Core.Camera;

using System.Numerics;
using System.Runtime.InteropServices;

/// <summary>Pure C# input for the third-person combat camera.</summary>
/// <param name="LookDelta">Mouse or right-stick look delta.</param>
/// <param name="FocusPosition">Player focus point in world space.</param>
/// <param name="TargetPosition">Current lock-on target position.</param>
/// <param name="HasTarget">Whether a valid lock-on target exists.</param>
/// <param name="ToggleLockOn">Whether lock-on was toggled this frame.</param>
/// <param name="DeltaSeconds">Elapsed frame time.</param>
/// <param name="Sensitivity">Radians per look-delta unit.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct CombatCameraInput(
    Vector2 LookDelta,
    Vector3 FocusPosition,
    Vector3 TargetPosition,
    bool HasTarget,
    bool ToggleLockOn,
    float DeltaSeconds,
    float Sensitivity
);
