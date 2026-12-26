namespace BladesOfTheDeccan.Game.Combat;

using System;
using BladesOfTheDeccan.Core.Contracts;
using BladesOfTheDeccan.Core.Input;
using Godot;

/// <summary>Samples remappable Godot actions into a Core input value.</summary>
public partial class CombatInputController : Node
{
    private StringName[] _actionNames = Array.Empty<StringName>();

    /// <summary>Gets the latest sampled input state.</summary>
    public CombatInputState CurrentState { get; private set; }

    public override void _Ready()
    {
        CombatInputMap.EnsureInstalled();
        CombatInputAction[] actions = Enum.GetValues<CombatInputAction>();
        _actionNames = new StringName[actions.Length];
        foreach (CombatInputAction action in actions)
        {
            _actionNames[(int)action] = new StringName(CombatInputMap.ActionName(action));
        }
    }

    public override void _ExitTree()
    {
        foreach (StringName actionName in _actionNames)
        {
            actionName.Dispose();
        }

        _actionNames = Array.Empty<StringName>();
    }

    public override void _PhysicsProcess(double delta)
    {
        _ = delta;
        Vector2 move = Input.GetVector(
            Name(CombatInputAction.MoveLeft),
            Name(CombatInputAction.MoveRight),
            Name(CombatInputAction.MoveForward),
            Name(CombatInputAction.MoveBackward)
        );

        bool attackPressed = TryReadAttack(out CombatDirection attackDirection);
        CombatDirection blockDirection = ReadBlockDirection(out bool blockHeld);

        CurrentState = new CombatInputState(
            new System.Numerics.Vector2(move.X, move.Y),
            attackDirection,
            attackPressed,
            blockDirection,
            blockHeld,
            Input.IsActionJustPressed(Name(CombatInputAction.Parry)),
            Input.IsActionJustPressed(Name(CombatInputAction.LockOn)),
            Input.IsActionJustPressed(Name(CombatInputAction.StreamlinedGuard))
        );
    }

    private bool TryReadAttack(out CombatDirection direction)
    {
        direction = CombatDirection.None;
        if (Input.IsActionJustPressed(Name(CombatInputAction.AttackLeft)))
        {
            direction = CombatDirection.Left;
        }
        else if (Input.IsActionJustPressed(Name(CombatInputAction.AttackRight)))
        {
            direction = CombatDirection.Right;
        }
        else if (Input.IsActionJustPressed(Name(CombatInputAction.AttackOverhead)))
        {
            direction = CombatDirection.Overhead;
        }
        else if (Input.IsActionJustPressed(Name(CombatInputAction.AttackThrust)))
        {
            direction = CombatDirection.Thrust;
        }

        return direction != CombatDirection.None;
    }

    private CombatDirection ReadBlockDirection(out bool held)
    {
        held = true;
        if (Input.IsActionPressed(Name(CombatInputAction.BlockLeft)))
        {
            return CombatDirection.Left;
        }

        if (Input.IsActionPressed(Name(CombatInputAction.BlockRight)))
        {
            return CombatDirection.Right;
        }

        if (Input.IsActionPressed(Name(CombatInputAction.BlockOverhead)))
        {
            return CombatDirection.Overhead;
        }

        if (Input.IsActionPressed(Name(CombatInputAction.BlockThrust)))
        {
            return CombatDirection.Thrust;
        }

        held = false;
        return CombatDirection.None;
    }

    private StringName Name(CombatInputAction action) => _actionNames[(int)action];
}
