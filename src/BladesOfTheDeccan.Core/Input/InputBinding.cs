namespace BladesOfTheDeccan.Core.Input;

using System.Runtime.InteropServices;

/// <summary>An engine-independent binding value used by Godot's InputMap adapter.</summary>
/// <param name="Action">Shared gameplay action.</param>
/// <param name="Device">Input device family.</param>
/// <param name="Kind">Concrete event kind.</param>
/// <param name="Code">Keyboard key, mouse button, gamepad button, or gamepad axis identifier.</param>
/// <param name="AxisValue">Signed axis direction; zero for buttons and keys.</param>
[StructLayout(LayoutKind.Sequential)]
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
