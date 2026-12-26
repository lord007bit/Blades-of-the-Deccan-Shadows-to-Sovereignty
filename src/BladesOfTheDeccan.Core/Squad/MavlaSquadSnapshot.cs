namespace BladesOfTheDeccan.Core.Squad;

using System.Numerics;
using System.Runtime.InteropServices;

/// <summary>A value-type snapshot of the current Mavla squad state.</summary>
/// <param name="Command">Active tactical command.</param>
/// <param name="Phase">Current deterministic squad phase.</param>
/// <param name="Anchor">Current formation anchor.</param>
/// <param name="TargetZone">Current focused target zone.</param>
/// <param name="Revision">Current order revision.</param>
/// <param name="SalvoCount">Number of coordinated salvos fired.</param>
/// <param name="VolleyRemainingSeconds">Time until the next salvo.</param>
/// <param name="HoldFire">Whether the current order holds fire.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct MavlaSquadSnapshot(
    MavlaCommand Command,
    MavlaSquadPhase Phase,
    Vector3 Anchor,
    Vector3 TargetZone,
    ulong Revision,
    int SalvoCount,
    float VolleyRemainingSeconds,
    bool HoldFire
);
