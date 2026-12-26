namespace BladesOfTheDeccan.Core.Input;

using System.Collections.Generic;

/// <summary>Default cross-device bindings for the sparring foundation.</summary>
public static class CombatInputBindings
{
    /// <summary>Returns a new mutable array of default bindings.</summary>
    /// <returns>Keyboard/mouse and gamepad bindings for every combat action.</returns>
    public static InputBinding[] CreateDefaults()
    {
        var bindings = new List<InputBinding>(CreateCombatDefaults());
        bindings.AddRange(CreateWave3Defaults());
        bindings.AddRange(CreateWave4Defaults());
        return bindings.ToArray();
    }

    private static InputBinding[] CreateCombatDefaults()
    {
        return new[]
        {
            InputBinding.Key(CombatInputAction.MoveForward, 87),
            InputBinding.Key(CombatInputAction.MoveBackward, 83),
            InputBinding.Key(CombatInputAction.MoveLeft, 65),
            InputBinding.Key(CombatInputAction.MoveRight, 68),
            InputBinding.Key(CombatInputAction.AttackLeft, 81),
            InputBinding.Mouse(CombatInputAction.AttackLeft, 1),
            InputBinding.Button(CombatInputAction.AttackLeft, 2),
            InputBinding.Key(CombatInputAction.AttackRight, 69),
            InputBinding.Mouse(CombatInputAction.AttackRight, 2),
            InputBinding.Button(CombatInputAction.AttackRight, 3),
            InputBinding.Key(CombatInputAction.AttackOverhead, 82),
            InputBinding.Mouse(CombatInputAction.AttackOverhead, 3),
            InputBinding.Button(CombatInputAction.AttackOverhead, 9),
            InputBinding.Key(CombatInputAction.AttackThrust, 70),
            InputBinding.Button(CombatInputAction.AttackThrust, 10),
            InputBinding.Key(CombatInputAction.BlockLeft, 90),
            InputBinding.Button(CombatInputAction.BlockLeft, 13),
            InputBinding.Key(CombatInputAction.BlockRight, 67),
            InputBinding.Button(CombatInputAction.BlockRight, 14),
            InputBinding.Key(CombatInputAction.BlockOverhead, 88),
            InputBinding.Button(CombatInputAction.BlockOverhead, 11),
            InputBinding.Key(CombatInputAction.BlockThrust, 86),
            InputBinding.Button(CombatInputAction.BlockThrust, 12),
            InputBinding.Key(CombatInputAction.Parry, 32),
            InputBinding.Button(CombatInputAction.Parry, 1),
            InputBinding.Key(CombatInputAction.LockOn, 71),
            InputBinding.Button(CombatInputAction.LockOn, 7),
            InputBinding.Key(CombatInputAction.StreamlinedGuard, 84),
            InputBinding.Button(CombatInputAction.StreamlinedGuard, 4),
            InputBinding.Axis(CombatInputAction.MoveForward, 1, -1.0f),
            InputBinding.Axis(CombatInputAction.MoveBackward, 1, 1.0f),
            InputBinding.Axis(CombatInputAction.MoveLeft, 0, -1.0f),
            InputBinding.Axis(CombatInputAction.MoveRight, 0, 1.0f),
            InputBinding.Axis(CombatInputAction.CameraLeft, 2, -1.0f),
            InputBinding.Axis(CombatInputAction.CameraRight, 2, 1.0f),
            InputBinding.Axis(CombatInputAction.CameraUp, 3, -1.0f),
            InputBinding.Axis(CombatInputAction.CameraDown, 3, 1.0f),
            InputBinding.Key(CombatInputAction.TargetNext, 4194306),
            InputBinding.Button(CombatInputAction.TargetNext, 8),
            InputBinding.Key(CombatInputAction.Encounter1v1, 49),
            InputBinding.Button(CombatInputAction.Encounter1v1, 0),
            InputBinding.Key(CombatInputAction.Encounter1v3, 51),
            InputBinding.Button(CombatInputAction.Encounter1v3, 5),
            InputBinding.Key(CombatInputAction.EncounterReset, 80),
            InputBinding.Button(CombatInputAction.EncounterReset, 6),
            InputBinding.Key(CombatInputAction.WeaponNext, 66),
            InputBinding.Axis(CombatInputAction.WeaponNext, 5, 1.0f),
        };
    }

    private static InputBinding[] CreateWave3Defaults()
    {
        return new[]
        {
            InputBinding.Key(CombatInputAction.Interact, 72),
            InputBinding.Button(CombatInputAction.Interact, 15),
            InputBinding.Key(CombatInputAction.Climb, 74),
            InputBinding.Button(CombatInputAction.Climb, 16),
            InputBinding.Key(CombatInputAction.Mantle, 75),
            InputBinding.Button(CombatInputAction.Mantle, 17),
            InputBinding.Key(CombatInputAction.Takedown, 76),
            InputBinding.Button(CombatInputAction.Takedown, 18),
            InputBinding.Key(CombatInputAction.ExtinguishMashal, 85),
            InputBinding.Button(CombatInputAction.ExtinguishMashal, 19),
            InputBinding.Key(CombatInputAction.ResetRoute, 73),
            InputBinding.Button(CombatInputAction.ResetRoute, 20),
            InputBinding.Key(CombatInputAction.RouteCheckpoint, 79),
            InputBinding.Button(CombatInputAction.RouteCheckpoint, 21),
            InputBinding.Key(CombatInputAction.RouteNext, 78),
            InputBinding.Button(CombatInputAction.RouteNext, 22),
            InputBinding.Key(CombatInputAction.ToggleMonsoon, 77),
            InputBinding.Button(CombatInputAction.ToggleMonsoon, 23),
            InputBinding.Key(CombatInputAction.ControlsReference, 89),
            InputBinding.Button(CombatInputAction.ControlsReference, 24),
        };
    }

    private static InputBinding[] CreateWave4Defaults()
    {
        return new[]
        {
            InputBinding.Key(CombatInputAction.SquadHoldChokepoint, 50),
            InputBinding.Mouse(CombatInputAction.SquadHoldChokepoint, 4),
            InputBinding.Button(CombatInputAction.SquadHoldChokepoint, 25),
            InputBinding.Key(CombatInputAction.SquadFlankAmbush, 52),
            InputBinding.Mouse(CombatInputAction.SquadFlankAmbush, 5),
            InputBinding.Button(CombatInputAction.SquadFlankAmbush, 26),
            InputBinding.Key(CombatInputAction.SquadVolley, 53),
            InputBinding.Mouse(CombatInputAction.SquadVolley, 6),
            InputBinding.Button(CombatInputAction.SquadVolley, 27),
            InputBinding.Key(CombatInputAction.SquadShadowStealth, 54),
            InputBinding.Mouse(CombatInputAction.SquadShadowStealth, 7),
            InputBinding.Button(CombatInputAction.SquadShadowStealth, 28),
            InputBinding.Key(CombatInputAction.ResetSiege, 55),
            InputBinding.Button(CombatInputAction.ResetSiege, 29),
            InputBinding.Key(CombatInputAction.ToggleFighterPreset, 56),
            InputBinding.Button(CombatInputAction.ToggleFighterPreset, 30),
            InputBinding.Key(CombatInputAction.ToggleTierDebug, 57),
            InputBinding.Button(CombatInputAction.ToggleTierDebug, 31),
        };
    }
}
