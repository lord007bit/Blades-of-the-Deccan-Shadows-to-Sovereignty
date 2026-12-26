namespace BladesOfTheDeccan.Core.Combat;

using System.Runtime.InteropServices;
using BladesOfTheDeccan.Core.Contracts;

/// <summary>An allocation-free AI command for a Godot duelist adapter.</summary>
/// <param name="Action">Requested action.</param>
/// <param name="MoveIndex">Index into the adapter's attack or guard move array.</param>
/// <param name="Direction">Directional attack or guard, or None for movement.</param>
/// <param name="MoveX">Planar X movement for the Move action.</param>
/// <param name="MoveY">Planar Y movement for the Move action.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct DuelistCommand(
    DuelistAction Action,
    int MoveIndex,
    CombatDirection Direction,
    float MoveX,
    float MoveY
);
