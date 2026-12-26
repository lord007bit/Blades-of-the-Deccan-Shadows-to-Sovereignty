namespace BladesOfTheDeccan.Core.Stealth;

using System.Numerics;
using System.Runtime.InteropServices;

/// <summary>Value-type guard state snapshot for Godot adapters and tests.</summary>
/// <param name="State">Current perception state.</param>
/// <param name="Exposure">Accumulated exposure in the range zero through one.</param>
/// <param name="LastKnownPosition">Most recently seen or alarmed position.</param>
/// <param name="InvestigationRemaining">Remaining investigation time in seconds.</param>
/// <param name="IsInvestigating">Whether the guard is investigating a last-known position.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct GuardPerceptionSnapshot(
    GuardPerceptionState State,
    float Exposure,
    Vector3 LastKnownPosition,
    float InvestigationRemaining,
    bool IsInvestigating
);
