namespace BladesOfTheDeccan.Core.Squad;

using System.Numerics;
using System.Runtime.InteropServices;

/// <summary>A deterministic formation anchor for one squad member.</summary>
/// <param name="UnitIndex">Zero-based squad member index.</param>
/// <param name="Position">World-space anchor position in metres.</param>
/// <param name="Forward">Normalized facing direction for the anchor.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct MavlaFormationAnchor(
    int UnitIndex,
    Vector3 Position,
    Vector3 Forward
);
