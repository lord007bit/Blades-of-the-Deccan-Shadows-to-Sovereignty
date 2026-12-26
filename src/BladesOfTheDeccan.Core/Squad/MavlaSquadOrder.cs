namespace BladesOfTheDeccan.Core.Squad;

using System.Numerics;
using System.Runtime.InteropServices;

/// <summary>An immutable tactical order published by the squad state machine.</summary>
/// <param name="Command">Requested tactical command.</param>
/// <param name="Anchor">Formation anchor in world metres.</param>
/// <param name="Direction">Requested facing or movement direction.</param>
/// <param name="TargetZone">Focused target-zone centre in world metres.</param>
/// <param name="Revision">Monotonically increasing order revision.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct MavlaSquadOrder(
    MavlaCommand Command,
    Vector3 Anchor,
    Vector3 Direction,
    Vector3 TargetZone,
    ulong Revision
);
