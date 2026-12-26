namespace BladesOfTheDeccan.Core.Combat;

using System.Runtime.InteropServices;
using BladesOfTheDeccan.Core.Contracts;

/// <summary>An allocation-free event payload for combat presentation adapters.</summary>
/// <param name="Type">Event category.</param>
/// <param name="Direction">Related direction, or <see cref="CombatDirection.None"/>.</param>
/// <param name="Value">Optional numeric magnitude.</param>
/// <param name="TargetId">Related target, or zero when not applicable.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct CombatEvent(
    CombatEventType Type,
    CombatDirection Direction,
    float Value,
    ulong TargetId
);
