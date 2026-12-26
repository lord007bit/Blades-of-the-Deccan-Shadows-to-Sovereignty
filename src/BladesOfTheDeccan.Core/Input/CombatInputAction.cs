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
    /// <summary>Interact with the nearest Wave 3 context.</summary>
    Interact,
    /// <summary>Start a rope or cliff climb.</summary>
    Climb,
    /// <summary>Mantle a nearby ledge.</summary>
    Mantle,
    /// <summary>Resolve a Wagh Nakh takedown.</summary>
    Takedown,
    /// <summary>Light or extinguish the carried mashal.</summary>
    ExtinguishMashal,
    /// <summary>Reset the active fort route.</summary>
    ResetRoute,
    /// <summary>Advance to the next route checkpoint.</summary>
    RouteCheckpoint,
    /// <summary>Cycle the active fort route.</summary>
    RouteNext,
    /// <summary>Toggle the monsoon rain and wet-stone preset.</summary>
    ToggleMonsoon,
    /// <summary>Show the Mouse+KB and Gamepad controls reference.</summary>
    ControlsReference,
    /// <summary>Order the Mavla squad to hold a chokepoint.</summary>
    SquadHoldChokepoint,
    /// <summary>Order the Mavla squad to flank or ambush.</summary>
    SquadFlankAmbush,
    /// <summary>Order a coordinated Mavla volley.</summary>
    SquadVolley,
    /// <summary>Order low-profile Mavla shadow stealth.</summary>
    SquadShadowStealth,
    /// <summary>Reset the playable siege stress arena.</summary>
    ResetSiege,
    /// <summary>Toggle the 120 and 180 fighter stress presets.</summary>
    ToggleFighterPreset,
    /// <summary>Toggle concentric tier bounds and labels.</summary>
    ToggleTierDebug,
}
