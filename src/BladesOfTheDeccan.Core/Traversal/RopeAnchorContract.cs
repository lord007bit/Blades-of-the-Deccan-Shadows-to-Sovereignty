namespace BladesOfTheDeccan.Core.Traversal;

using System.Numerics;

/// <summary>Rope anchor data required for a climbing transition.</summary>
/// <param name="Id">Stable anchor identifier.</param>
/// <param name="Position">Anchor position in world metres.</param>
/// <param name="MaxReach">Maximum interaction distance in metres.</param>
/// <param name="DurationSeconds">Nominal transition duration.</param>
public readonly record struct RopeAnchorContract(
    int Id,
    Vector3 Position,
    float MaxReach = 2.0f,
    float DurationSeconds = 1.0f
);
