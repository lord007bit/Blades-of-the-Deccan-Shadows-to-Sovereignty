namespace BladesOfTheDeccan.Core.Input;

using System.Numerics;
using BladesOfTheDeccan.Core.Contracts;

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
}

/// <summary>Input device family for a binding.</summary>
public enum InputDevice
{
    /// <summary>Keyboard or mouse.</summary>
    KeyboardMouse,
    /// <summary>Remappable gamepad button or axis.</summary>
    Gamepad,
}

/// <summary>Concrete input event kind stored by a binding.</summary>
public enum InputBindingKind
{
    /// <summary>Physical keyboard key.</summary>
    Key,
    /// <summary>Mouse button.</summary>
    MouseButton,
    /// <summary>Gamepad digital button.</summary>
    GamepadButton,
    /// <summary>Signed gamepad analog axis.</summary>
    GamepadAxis,
}

/// <summary>An engine-independent binding value used by Godot's InputMap adapter.</summary>
/// <param name="Action">Shared gameplay action.</param>
/// <param name="Device">Input device family.</param>
/// <param name="Kind">Concrete event kind.</param>
/// <param name="Code">Keyboard key, mouse button, gamepad button, or gamepad axis identifier.</param>
/// <param name="AxisValue">Signed axis direction; zero for buttons and keys.</param>
public readonly record struct InputBinding(
    CombatInputAction Action,
    InputDevice Device,
    InputBindingKind Kind,
    int Code,
    float AxisValue
)
{
    /// <summary>Creates a physical keyboard binding.</summary>
    /// <param name="action">Gameplay action.</param>
    /// <param name="code">Godot Key value.</param>
    /// <returns>An immutable binding.</returns>
    public static InputBinding Key(CombatInputAction action, int code) =>
        new(action, InputDevice.KeyboardMouse, InputBindingKind.Key, code, 0.0f);

    /// <summary>Creates a mouse button binding.</summary>
    /// <param name="action">Gameplay action.</param>
    /// <param name="code">Godot MouseButton value.</param>
    /// <returns>An immutable binding.</returns>
    public static InputBinding Mouse(CombatInputAction action, int code) =>
        new(action, InputDevice.KeyboardMouse, InputBindingKind.MouseButton, code, 0.0f);

    /// <summary>Creates a gamepad button binding.</summary>
    /// <param name="action">Gameplay action.</param>
    /// <param name="code">Godot JoyButton value.</param>
    /// <returns>An immutable binding.</returns>
    public static InputBinding Button(CombatInputAction action, int code) =>
        new(action, InputDevice.Gamepad, InputBindingKind.GamepadButton, code, 0.0f);

    /// <summary>Creates a signed gamepad axis binding.</summary>
    /// <param name="action">Gameplay action.</param>
    /// <param name="code">Godot JoyAxis value.</param>
    /// <param name="axisValue">Positive or negative axis direction.</param>
    /// <returns>An immutable binding.</returns>
    public static InputBinding Axis(CombatInputAction action, int code, float axisValue) =>
        new(action, InputDevice.Gamepad, InputBindingKind.GamepadAxis, code, axisValue);
}

/// <summary>A value-type snapshot of all gameplay input needed by Core combat.</summary>
/// <param name="Move">Normalized movement vector.</param>
/// <param name="AttackDirection">Requested attack direction, or None.</param>
/// <param name="AttackPressed">Whether an attack was pressed this frame.</param>
/// <param name="BlockDirection">Held directional guard, or None.</param>
/// <param name="BlockHeld">Whether a directional guard is held.</param>
/// <param name="ParryPressed">Whether parry was pressed this frame.</param>
/// <param name="LockOnPressed">Whether lock-on was pressed this frame.</param>
/// <param name="StreamlinedGuardPressed">Whether the accessibility toggle was pressed.</param>
public readonly record struct CombatInputState(
    Vector2 Move,
    CombatDirection AttackDirection,
    bool AttackPressed,
    CombatDirection BlockDirection,
    bool BlockHeld,
    bool ParryPressed,
    bool LockOnPressed,
    bool StreamlinedGuardPressed
);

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
            InputBinding.Button(CombatInputAction.StreamlinedGuard, 4),
            InputBinding.Axis(CombatInputAction.MoveForward, 1, -1.0f),
            InputBinding.Axis(CombatInputAction.MoveBackward, 1, 1.0f),
            InputBinding.Axis(CombatInputAction.MoveLeft, 0, -1.0f),
            InputBinding.Axis(CombatInputAction.MoveRight, 0, 1.0f),
            InputBinding.Axis(CombatInputAction.CameraLeft, 2, -1.0f),
            InputBinding.Axis(CombatInputAction.CameraRight, 2, 1.0f),
            InputBinding.Axis(CombatInputAction.CameraUp, 3, -1.0f),
            InputBinding.Axis(CombatInputAction.CameraDown, 3, 1.0f),
        };
    }
}
