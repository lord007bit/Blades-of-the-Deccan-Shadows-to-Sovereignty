namespace BladesOfTheDeccan.Core.Camera;

using System.Numerics;
using System.Runtime.InteropServices;

/// <summary>Engine-independent camera transform values.</summary>
/// <param name="Position">World-space camera position.</param>
/// <param name="Forward">Normalized look direction.</param>
/// <param name="Up">Normalized up direction.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct CombatCameraPose(
    Vector3 Position,
    Vector3 Forward,
    Vector3 Up
);
