namespace BladesOfTheDeccan.Core.Input;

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
