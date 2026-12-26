namespace BladesOfTheDeccan.Core.Traversal;

using System.Numerics;
using System.Runtime.InteropServices;

/// <summary>Ledge data required for a mantle transition.</summary>
/// <param name="Id">Stable ledge identifier.</param>
/// <param name="Position">Ledge position in world metres.</param>
/// <param name="Forward">Direction onto the ledge.</param>
/// <param name="MaxReach">Maximum interaction distance in metres.</param>
/// <param name="DurationSeconds">Nominal transition duration.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct LedgeContract(
    int Id,
    Vector3 Position,
    Vector3 Forward,
    float MaxReach = 2.0f,
    float DurationSeconds = 0.8f
);
