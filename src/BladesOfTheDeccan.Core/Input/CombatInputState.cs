namespace BladesOfTheDeccan.Core.Input;

using System.Numerics;
using System.Runtime.InteropServices;
using BladesOfTheDeccan.Core.Contracts;

/// <summary>A value-type snapshot of all gameplay input needed by Core combat.</summary>
/// <param name="Move">Normalized movement vector.</param>
/// <param name="AttackDirection">Requested attack direction, or None.</param>
/// <param name="AttackPressed">Whether an attack was pressed this frame.</param>
/// <param name="BlockDirection">Held directional guard, or None.</param>
/// <param name="BlockHeld">Whether a directional guard is held.</param>
/// <param name="ParryPressed">Whether parry was pressed this frame.</param>
/// <param name="LockOnPressed">Whether lock-on was pressed this frame.</param>
/// <param name="StreamlinedGuardPressed">Whether the accessibility toggle was pressed.</param>
/// <param name="TargetNextPressed">Whether the lock-on target should advance.</param>
/// <param name="Encounter1v1Pressed">Whether the 1v1 encounter was requested.</param>
/// <param name="Encounter1v3Pressed">Whether the 1v3 encounter was requested.</param>
/// <param name="EncounterResetPressed">Whether the encounter should reset.</param>
    /// <param name="WeaponNextPressed">Whether the next weapon loadout was requested.</param>
    /// <param name="SquadHoldChokepointPressed">Whether the squad should hold its chokepoint.</param>
    /// <param name="SquadFlankAmbushPressed">Whether the squad should flank or ambush.</param>
    /// <param name="SquadVolleyPressed">Whether a coordinated volley was requested.</param>
    /// <param name="SquadShadowStealthPressed">Whether the squad should enter shadow stealth.</param>
    /// <param name="ResetSiegePressed">Whether the siege arena should reset.</param>
    /// <param name="ToggleFighterPresetPressed">Whether the stress preset should toggle.</param>
    /// <param name="ToggleTierDebugPressed">Whether tier bounds should toggle.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct CombatInputState(
    Vector2 Move,
    CombatDirection AttackDirection,
    bool AttackPressed,
    CombatDirection BlockDirection,
    bool BlockHeld,
    bool ParryPressed,
    bool LockOnPressed,
    bool StreamlinedGuardPressed,
    bool TargetNextPressed,
    bool Encounter1v1Pressed = false,
    bool Encounter1v3Pressed = false,
    bool EncounterResetPressed = false,
    bool WeaponNextPressed = false,
    bool SquadHoldChokepointPressed = false,
    bool SquadFlankAmbushPressed = false,
    bool SquadVolleyPressed = false,
    bool SquadShadowStealthPressed = false,
    bool ResetSiegePressed = false,
    bool ToggleFighterPresetPressed = false,
    bool ToggleTierDebugPressed = false
);
