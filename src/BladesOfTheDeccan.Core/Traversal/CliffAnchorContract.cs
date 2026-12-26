namespace BladesOfTheDeccan.Core.Traversal;

using System.Numerics;
using System.Runtime.InteropServices;

/// <summary>Cliff anchor data required for a climbing transition.</summary>
/// <param name="Id">Stable anchor identifier.</param>
/// <param name="Position">Anchor position in world metres.</param>
/// <param name="Normal">Outward cliff normal.</param>
/// <param name="MaxReach">Maximum interaction distance in metres.</param>
/// <param name="DurationSeconds">Nominal transition duration.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct CliffAnchorContract(
    int Id,
    Vector3 Position,
    Vector3 Normal,
    float MaxReach = 2.0f,
    float DurationSeconds = 1.0f
);
