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

        CombatDirection attackDirection = CombatDirection.None;
        bool attackPressed = false;
        if (Input.IsActionJustPressed(Name(CombatInputAction.AttackLeft)))
        {
            attackDirection = CombatDirection.Left;
            attackPressed = true;
        }
        else if (Input.IsActionJustPressed(Name(CombatInputAction.AttackRight)))
        {
            attackDirection = CombatDirection.Right;
            attackPressed = true;
        }
        else if (Input.IsActionJustPressed(Name(CombatInputAction.AttackOverhead)))
        {
            attackDirection = CombatDirection.Overhead;
            attackPressed = true;
        }
        else if (Input.IsActionJustPressed(Name(CombatInputAction.AttackThrust)))
        {
            attackDirection = CombatDirection.Thrust;
            attackPressed = true;
        }

        CombatDirection blockDirection = CombatDirection.None;
        bool blockHeld = false;
        if (Input.IsActionPressed(Name(CombatInputAction.BlockLeft)))
        {
            blockDirection = CombatDirection.Left;
            blockHeld = true;
        }
        else if (Input.IsActionPressed(Name(CombatInputAction.BlockRight)))
        {
            blockDirection = CombatDirection.Right;
            blockHeld = true;
        }
        else if (Input.IsActionPressed(Name(CombatInputAction.BlockOverhead)))
        {
            blockDirection = CombatDirection.Overhead;
            blockHeld = true;
        }
        else if (Input.IsActionPressed(Name(CombatInputAction.BlockThrust)))
        {
            blockDirection = CombatDirection.Thrust;
            blockHeld = true;
        }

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

    private StringName Name(CombatInputAction action) => _actionNames[(int)action];
}
