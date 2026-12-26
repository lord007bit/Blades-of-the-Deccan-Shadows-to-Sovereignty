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

/// <summary>A value-type snapshot of the current Mavla squad state.</summary>
/// <param name="Command">Active tactical command.</param>
/// <param name="Phase">Current deterministic squad phase.</param>
/// <param name="Anchor">Current formation anchor.</param>
/// <param name="TargetZone">Current focused target zone.</param>
/// <param name="Revision">Current order revision.</param>
/// <param name="SalvoCount">Number of coordinated salvos fired.</param>
/// <param name="VolleyRemainingSeconds">Time until the next salvo.</param>
/// <param name="HoldFire">Whether Shadow Stealth is holding fire.</param>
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
