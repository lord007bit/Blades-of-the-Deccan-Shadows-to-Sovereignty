namespace BladesOfTheDeccan.Core.Crowd;

using System.Numerics;
using System.Runtime.InteropServices;

/// <summary>Visual contract for a coordinated volley arrow.</summary>
/// <param name="Id">Stable visual identifier.</param>
/// <param name="Source">Arrow origin in world metres.</param>
/// <param name="Destination">Arrow target in world metres.</param>
/// <param name="Progress">Normalized flight progress from zero through one.</param>
/// <param name="Active">Whether the pooled visual is currently firing.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct CrowdArrowVisual(
    int Id,
    Vector3 Source,
    Vector3 Destination,
    float Progress,
    bool Active
);
