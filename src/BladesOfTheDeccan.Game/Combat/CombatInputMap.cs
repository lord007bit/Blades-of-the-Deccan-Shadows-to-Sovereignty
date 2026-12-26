namespace BladesOfTheDeccan.Game.Combat;

using System;
using System.Collections.Generic;
using BladesOfTheDeccan.Core.Input;
using Godot;

/// <summary>Installs and remaps Godot InputMap events from Core binding values.</summary>
public static class CombatInputMap
{
    private static readonly List<InputBinding> Bindings = new(CombatInputBindings.CreateDefaults());
    private static bool _installed;

    /// <summary>Gets the current binding catalog.</summary>
    public static IReadOnlyList<InputBinding> CurrentBindings => Bindings;

    /// <summary>Installs all default actions and their cross-device events.</summary>
    public static void Install()
    {
        foreach (CombatInputAction action in Enum.GetValues<CombatInputAction>())
        {
            RebuildAction(action);
        }

        _installed = true;
    }

    /// <summary>Installs defaults once for the current process.</summary>
    public static void EnsureInstalled()
    {
        if (!_installed)
        {
            Install();
        }
    }

    /// <summary>Restores the default binding catalog and InputMap events.</summary>
    public static void Reset()
    {
        Bindings.Clear();
        Bindings.AddRange(CombatInputBindings.CreateDefaults());
        _installed = false;
        EnsureInstalled();
    }

    /// <summary>Replaces one binding while preserving other device bindings.</summary>
    /// <param name="binding">New key, mouse, gamepad button, or gamepad axis binding.</param>
    public static void Remap(InputBinding binding)
    {
        int index = Bindings.FindIndex(candidate =>
            candidate.Action == binding.Action
            && candidate.Device == binding.Device
            && candidate.Kind == binding.Kind
            && (binding.Kind != InputBindingKind.GamepadAxis || candidate.Code == binding.Code)
        );
        if (index >= 0)
        {
            Bindings[index] = binding;
        }
        else
        {
            Bindings.Add(binding);
        }

        RebuildAction(binding.Action);
    }

    /// <summary>Gets the stable InputMap name for an action.</summary>
    /// <param name="action">Core action enum value.</param>
    /// <returns>Snake-case action name.</returns>
    public static string ActionName(CombatInputAction action) => action switch
    {
        CombatInputAction.MoveForward => "move_forward",
        CombatInputAction.MoveBackward => "move_backward",
        CombatInputAction.MoveLeft => "move_left",
        CombatInputAction.MoveRight => "move_right",
        CombatInputAction.AttackLeft => "attack_left",
        CombatInputAction.AttackRight => "attack_right",
        CombatInputAction.AttackOverhead => "attack_overhead",
        CombatInputAction.AttackThrust => "attack_thrust",
        CombatInputAction.BlockLeft => "block_left",
        CombatInputAction.BlockRight => "block_right",
        CombatInputAction.BlockOverhead => "block_overhead",
        CombatInputAction.BlockThrust => "block_thrust",
        CombatInputAction.Parry => "parry",
        CombatInputAction.LockOn => "lock_on",
        CombatInputAction.StreamlinedGuard => "streamlined_guard",
        CombatInputAction.CameraLeft => "camera_left",
        CombatInputAction.CameraRight => "camera_right",
        CombatInputAction.CameraUp => "camera_up",
        CombatInputAction.CameraDown => "camera_down",
        CombatInputAction.TargetNext => "target_next",
        CombatInputAction.Encounter1v1 => "encounter_1v1",
        CombatInputAction.Encounter1v3 => "encounter_1v3",
        CombatInputAction.EncounterReset => "encounter_reset",
        CombatInputAction.WeaponNext => "weapon_next",
        CombatInputAction.Interact => "interact",
        CombatInputAction.Climb => "climb",
        CombatInputAction.Mantle => "mantle",
        CombatInputAction.Takedown => "takedown",
        CombatInputAction.ExtinguishMashal => "extinguish_mashal",
        CombatInputAction.ResetRoute => "reset_route",
        CombatInputAction.RouteCheckpoint => "route_checkpoint",
        CombatInputAction.RouteNext => "route_next",
        CombatInputAction.ToggleMonsoon => "toggle_monsoon",
        CombatInputAction.ControlsReference => "controls_reference",
        CombatInputAction.SquadHoldChokepoint => "squad_hold_chokepoint",
        CombatInputAction.SquadFlankAmbush => "squad_flank_ambush",
        CombatInputAction.SquadVolley => "squad_volley",
        CombatInputAction.SquadShadowStealth => "squad_shadow_stealth",
        CombatInputAction.ResetSiege => "reset_siege",
        CombatInputAction.ToggleFighterPreset => "toggle_fighter_preset",
        CombatInputAction.ToggleTierDebug => "toggle_tier_debug",
        _ => throw new ArgumentOutOfRangeException(nameof(action)),
    };

    private static void RebuildAction(CombatInputAction action)
    {
        string name = ActionName(action);
        if (!InputMap.HasAction(name))
        {
            InputMap.AddAction(name, 0.20f);
        }

        InputMap.ActionEraseEvents(name);
        foreach (InputBinding binding in Bindings)
        {
            if (binding.Action != action)
            {
                continue;
            }

            InputEvent inputEvent = CreateEvent(binding);
            InputMap.ActionAddEvent(name, inputEvent);
        }
    }

    private static InputEvent CreateEvent(InputBinding binding) => binding.Kind switch
    {
        InputBindingKind.Key => new InputEventKey
        {
            PhysicalKeycode = (Key)binding.Code,
        },
        InputBindingKind.MouseButton => new InputEventMouseButton
        {
            ButtonIndex = (MouseButton)binding.Code,
        },
        InputBindingKind.GamepadButton => new InputEventJoypadButton
        {
            ButtonIndex = (JoyButton)binding.Code,
        },
        InputBindingKind.GamepadAxis => new InputEventJoypadMotion
        {
            Axis = (JoyAxis)binding.Code,
            AxisValue = binding.AxisValue,
        },
        _ => throw new ArgumentOutOfRangeException(nameof(binding)),
    };
}
