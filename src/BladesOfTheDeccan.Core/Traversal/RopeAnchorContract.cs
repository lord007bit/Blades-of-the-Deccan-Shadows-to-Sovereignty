namespace BladesOfTheDeccan.Core.Traversal;

using System.Numerics;
using System.Runtime.InteropServices;

/// <summary>Rope anchor data required for a climbing transition.</summary>
/// <param name="Id">Stable anchor identifier.</param>
/// <param name="Position">Anchor position in world metres.</param>
/// <param name="MaxReach">Maximum interaction distance in metres.</param>
/// <param name="DurationSeconds">Nominal transition duration.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct RopeAnchorContract(
    int Id,
    Vector3 Position,
    float MaxReach = 2.0f,
    float DurationSeconds = 1.0f
);
