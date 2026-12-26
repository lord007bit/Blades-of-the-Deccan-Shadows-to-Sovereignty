namespace BladesOfTheDeccan.Game.Wave3;

using System;
using BladesOfTheDeccan.Core.Traversal;
using Godot;
using NumericsVector3 = System.Numerics.Vector3;

/// <summary>Applies Core rope, cliff, and ledge transitions to a Godot player body.</summary>
public sealed class FortTraversalController
{
    private readonly CharacterBody3D _player;
    private readonly TraversalStateMachine _state = new();
    private readonly RopeAnchorContract _rope;
    private readonly CliffAnchorContract _cliff;
    private readonly LedgeContract[] _ledges;
    private TransitionPhase _phase;
    private Vector3 _transitionStart;
    private Vector3 _transitionEnd;
    private LedgeContract _activeLedge;
    private float _transitionDuration;
    private float _transitionElapsed;

    /// <summary>Creates the western rope/cliff ascent and its rampart mantle.</summary>
    public FortTraversalController(CharacterBody3D player)
    {
        _player = player ?? throw new ArgumentNullException(nameof(player));
        _rope = new RopeAnchorContract(1, ToCore(new Vector3(-12.0f, 1.2f, 14.0f)), 5.0f, 2.4f);
        _cliff = new CliffAnchorContract(2, ToCore(new Vector3(-11.0f, 1.2f, 12.0f)), NumericsVector3.UnitX, 5.0f, 2.2f);
        _ledges = new[]
        {
            new LedgeContract(
                3,
                ToCore(new Vector3(-10.0f, 4.4f, 10.0f)),
                NumericsVector3.Normalize(new NumericsVector3(2.0f, 0.0f, -4.0f)),
                6.0f,
                0.5f
            ),
        };
    }

    /// <summary>Gets whether a physical transition is active.</summary>
    public bool IsTraversing => _phase != TransitionPhase.None;

    /// <summary>Gets the current Core traversal state.</summary>
    public VerticalTraversalState State => _state.State;

    /// <summary>Gets the active anchor or ledge identifier.</summary>
    public int ActiveAnchorId => _state.ActiveAnchorId;

    /// <summary>Returns a contextual climb prompt when an anchor is in reach.</summary>
    public string GetClimbPrompt()
    {
        if (_state.State != VerticalTraversalState.Grounded)
        {
            return string.Empty;
        }

        Vector3 position = _player.GlobalPosition;
        if ((position - ToGodot(_rope.Position)).Length() <= _rope.MaxReach)
        {
            return "J  Climb rope to the western rampart";
        }

        if ((position - ToGodot(_cliff.Position)).Length() <= _cliff.MaxReach)
        {
            return "J  Climb the basalt cliff";
        }

        return string.Empty;
    }

    /// <summary>Returns a contextual mantle prompt when a ledge is in reach.</summary>
    public string GetMantlePrompt()
    {
        if (_state.State != VerticalTraversalState.Grounded)
        {
            return string.Empty;
        }

        foreach (LedgeContract ledge in _ledges)
        {
            Vector3 target = ToGodot(ledge.Position);
            float distance = (_player.GlobalPosition - target).Length();
            if (distance > 0.5f && distance <= ledge.MaxReach)
            {
                return "K  Mantle onto the rampart";
            }
        }

        return string.Empty;
    }

    /// <summary>Starts the nearest rope or cliff climb.</summary>
    public bool TryStartClimb()
    {
        if (_state.State != VerticalTraversalState.Grounded)
        {
            return false;
        }

        Vector3 position = _player.GlobalPosition;
        if ((position - ToGodot(_rope.Position)).Length() <= _rope.MaxReach
            && _state.BeginRopeClimb(_rope, ToCore(position)))
        {
            _activeLedge = _ledges[0];
            BeginTransition(ToGodot(_rope.Position) + new Vector3(0.0f, 3.2f, 0.0f), _rope.DurationSeconds, TransitionPhase.Climb);
            return true;
        }

        if ((position - ToGodot(_cliff.Position)).Length() <= _cliff.MaxReach
            && _state.BeginCliffClimb(_cliff, ToCore(position)))
        {
            _activeLedge = _ledges[0];
            BeginTransition(ToGodot(_cliff.Position) + new Vector3(0.0f, 3.2f, 0.0f), _cliff.DurationSeconds, TransitionPhase.Climb);
            return true;
        }

        return false;
    }

    /// <summary>Starts a grounded ledge mantle when one is in reach.</summary>
    public bool TryStartMantle()
    {
        if (_state.State != VerticalTraversalState.Grounded)
        {
            return false;
        }

        foreach (LedgeContract ledge in _ledges)
        {
            float distance = (_player.GlobalPosition - ToGodot(ledge.Position)).Length();
            if (distance > 0.5f && distance <= ledge.MaxReach
                && _state.BeginGroundedMantle(ledge, ToCore(_player.GlobalPosition)))
            {
                _activeLedge = ledge;
                BeginTransition(ToGodot(ledge.Position), ledge.DurationSeconds, TransitionPhase.Mantle);
                return true;
            }
        }

        return false;
    }

    /// <summary>Advances the physical climb/mantle interpolation.</summary>
    public void Update(float delta)
    {
        if (_phase == TransitionPhase.None || delta <= 0.0f)
        {
            return;
        }

        _transitionElapsed += delta;
        float progress = Math.Clamp(_transitionElapsed / _transitionDuration, 0.0f, 1.0f);
        float eased = progress * progress * (3.0f - (2.0f * progress));
        _player.GlobalPosition = _transitionStart.Lerp(_transitionEnd, eased);
        _player.Velocity = Vector3.Zero;
        if (progress < 1.0f)
        {
            return;
        }

        if (_phase == TransitionPhase.Climb)
        {
            _player.GlobalPosition = _transitionEnd;
            if (_state.BeginLedgeMantle(_activeLedge, ToCore(_player.GlobalPosition)))
            {
                _phase = TransitionPhase.Mantle;
                _transitionStart = _player.GlobalPosition;
                _transitionEnd = ToGodot(_activeLedge.Position);
                _transitionDuration = _activeLedge.DurationSeconds;
                _transitionElapsed = 0.0f;
                return;
            }
        }

        FinishTransition();
    }

    /// <summary>Cancels an active transition and returns control to grounded movement.</summary>
    public void Cancel()
    {
        _state.Cancel();
        _phase = TransitionPhase.None;
        _transitionElapsed = 0.0f;
    }

    private void BeginTransition(Vector3 end, float duration, TransitionPhase phase)
    {
        _transitionStart = _player.GlobalPosition;
        _transitionEnd = end;
        _transitionDuration = MathF.Max(0.01f, duration);
        _transitionElapsed = 0.0f;
        _phase = phase;
    }

    private void FinishTransition()
    {
        _player.GlobalPosition = _transitionEnd;
        _state.Cancel();
        _phase = TransitionPhase.None;
        _transitionElapsed = 0.0f;
    }

    private static NumericsVector3 ToCore(Vector3 value) => new(value.X, value.Y, value.Z);

    private static Vector3 ToGodot(NumericsVector3 value) => new(value.X, value.Y, value.Z);

    private enum TransitionPhase
    {
        None,
        Climb,
        Mantle,
    }
}
