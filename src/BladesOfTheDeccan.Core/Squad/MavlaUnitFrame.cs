namespace BladesOfTheDeccan.Core.Squad;

using System.Numerics;
using System.Runtime.InteropServices;

/// <summary>Frame data for one squad member used by stealth and formation rules.</summary>
/// <param name="Position">Current world-space position in metres.</param>
/// <param name="Normal">Surface normal used for analytical light exposure.</param>
/// <param name="IsCovered">Whether cover discipline currently suppresses exposure.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct MavlaUnitFrame(
    Vector3 Position,
    Vector3 Normal,
    bool IsCovered
);
