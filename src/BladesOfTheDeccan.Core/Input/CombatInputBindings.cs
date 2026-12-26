namespace BladesOfTheDeccan.Core.Input;

/// <summary>Default cross-device bindings for the sparring foundation.</summary>
public static class CombatInputBindings
{
    /// <summary>Returns a new mutable array of default bindings.</summary>
    /// <returns>Keyboard/mouse and gamepad bindings for every combat action.</returns>
    public static InputBinding[] CreateDefaults()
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
            InputBinding.Key(CombatInputAction.StreamlinedGuard, 71),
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
            InputBinding.Key(CombatInputAction.EncounterReset, 82),
            InputBinding.Button(CombatInputAction.EncounterReset, 6),
            InputBinding.Key(CombatInputAction.WeaponNext, 66),
            InputBinding.Axis(CombatInputAction.WeaponNext, 5, 1.0f),
        };
    }
}
