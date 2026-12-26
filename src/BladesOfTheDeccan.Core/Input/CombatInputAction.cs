namespace BladesOfTheDeccan.Core.Input;

/// <summary>Actions shared by keyboard/mouse and gamepad bindings.</summary>
public enum CombatInputAction
{
    /// <summary>Forward locomotion.</summary>
    MoveForward,
    /// <summary>Backward locomotion.</summary>
    MoveBackward,
    /// <summary>Left locomotion.</summary>
    MoveLeft,
    /// <summary>Right locomotion.</summary>
    MoveRight,
    /// <summary>Left attack.</summary>
    AttackLeft,
    /// <summary>Right attack.</summary>
    AttackRight,
    /// <summary>Overhead attack.</summary>
    AttackOverhead,
    /// <summary>Thrust attack.</summary>
    AttackThrust,
    /// <summary>Left directional guard.</summary>
    BlockLeft,
    /// <summary>Right directional guard.</summary>
    BlockRight,
    /// <summary>Overhead directional guard.</summary>
    BlockOverhead,
    /// <summary>Thrust directional guard.</summary>
    BlockThrust,
    /// <summary>Timing parry.</summary>
    Parry,
    /// <summary>Toggle third-person lock-on.</summary>
    LockOn,
    /// <summary>Toggle Streamlined Guard.</summary>
    StreamlinedGuard,
    /// <summary>Look left with a gamepad.</summary>
    CameraLeft,
    /// <summary>Look right with a gamepad.</summary>
    CameraRight,
    /// <summary>Look up with a gamepad.</summary>
    CameraUp,
    /// <summary>Look down with a gamepad.</summary>
    CameraDown,
    /// <summary>Cycle the lock-on target during group sparring.</summary>
    TargetNext,
    /// <summary>Start a one-versus-one courtyard encounter.</summary>
    Encounter1v1,
    /// <summary>Start a one-versus-three courtyard encounter.</summary>
    Encounter1v3,
    /// <summary>Reset the current courtyard encounter.</summary>
    EncounterReset,
    /// <summary>Cycle to the next weapon loadout.</summary>
    WeaponNext,
}
