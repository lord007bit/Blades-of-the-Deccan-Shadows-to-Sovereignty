namespace BladesOfTheDeccan.Game.Combat;

using System;
using BladesOfTheDeccan.Core.Combat;
using BladesOfTheDeccan.Core.Contracts;
using Godot;

/// <summary>Godot adapter for one deterministic sparring duelist.</summary>
public partial class DuelistController : Node
{
    private WeaponContract _weapon;
    private CombatStateMachine? _combat;
    private DuelistAI? _ai;
    private AttackMoveContract[] _attacks = Array.Empty<AttackMoveContract>();
    private AttackMoveContract[] _blocks = Array.Empty<AttackMoveContract>();
    private AttackMoveContract _currentMove;
    private CharacterBody3D? _body;
    private ProceduralHumanoidRig? _rig;
    private Node3D? _target;
    private Vector3 _spawnPosition;
    private Vector3 _spawnRotation;
    private bool _hasCurrentMove;
    private bool _hitDone;

    /// <summary>Gets or sets the physical body driven by this controller.</summary>
    public CharacterBody3D? Body
    {
        get => _body;
        set => _body = value;
    }

    /// <summary>Gets or sets the player target.</summary>
    public Node3D? Target
    {
        get => _target;
        set => _target = value;
    }

    /// <summary>Gets the stable body identifier used for hit deduplication.</summary>
    public ulong Id => _body is null ? 0UL : (ulong)_body.GetInstanceId();

    /// <summary>Gets the engine-independent combat state, when configured.</summary>
    public CombatStateMachine? Combat => _combat;

    /// <summary>Gets the latest combat snapshot for HUD and telemetry.</summary>
    public CombatSnapshot Snapshot => _combat?.Snapshot ?? default;

    /// <summary>Gets whether a current attack should display a telegraph.</summary>
    public bool HasTelegraph
    {
        get
        {
            if (!_hasCurrentMove || _combat is null)
            {
                return false;
            }

            CombatPhase phase = _combat.Snapshot.Phase;
            return phase == CombatPhase.Windup || phase == CombatPhase.Active;
        }
    }

    /// <summary>Gets the current attack's gold/red/neutral telegraph.</summary>
    public CombatTelegraph Telegraph => _hasCurrentMove
        ? CombatStateMachine.GetTelegraph(_currentMove)
        : default;

    /// <summary>Configures the body, target, immutable moves, and shared token coordinator.</summary>
    public void Configure(
        CharacterBody3D body,
        Node3D target,
        WeaponContract weapon,
        AttackMoveContract[] attacks,
        AttackMoveContract[] blocks,
        AttackTokenCoordinator tokens
    )
    {
        _body = body ?? throw new ArgumentNullException(nameof(body));
        _rig = body.GetNodeOrNull<ProceduralHumanoidRig>("Rig");
        _target = target ?? throw new ArgumentNullException(nameof(target));
        _weapon = weapon;
        _attacks = attacks ?? throw new ArgumentNullException(nameof(attacks));
        _blocks = blocks ?? throw new ArgumentNullException(nameof(blocks));
        _ = tokens ?? throw new ArgumentNullException(nameof(tokens));
        _spawnPosition = body.Position;
        _spawnRotation = body.Rotation;
        _combat = new CombatStateMachine(weapon);
        _ai = new DuelistAI(attacks, blocks, tokens);
        Reset();
    }

    /// <summary>Advances one deterministic AI/combat step in courtyard order.</summary>
    public void Tick(float delta, CombatStateMachine targetCombat)
    {
        if (!CanTick(targetCombat) || _combat is null || _ai is null || _body is null || _target is null)
        {
            return;
        }

        Vector3 offset = _target.GlobalPosition - _body.GlobalPosition;
        offset.Y = 0.0f;
        float distance = offset.Length();
        if (offset.LengthSquared() > 0.0001f)
        {
            _body.LookAt(_target.GlobalPosition, Vector3.Up);
        }

        Vector2 toward = distance > 0.001f
            ? new Vector2(offset.X / distance, offset.Z / distance)
            : Vector2.Zero;
        DuelistCommand command = _ai.Update(new DuelistAIInput(
            Id,
            _combat.Snapshot,
            targetCombat.Snapshot,
            new System.Numerics.Vector2(toward.X, toward.Y),
            distance,
            delta,
            true
        ));
        ApplyCommand(command);
        MoveBody(command, delta);
        _combat.Tick(delta);
        _rig?.SetAttackVisual(_combat.Snapshot, _hasCurrentMove);
        ResolveActiveHit(targetCombat);
        if (_combat.Snapshot.Phase == CombatPhase.Defeated)
        {
            _ai.ReleaseToken();
            _body.Visible = false;
            _body.CollisionLayer = 0;
        }
    }

    /// <summary>Moves this duelist and updates its encounter respawn transform.</summary>
    /// <param name="position">New spawn position in world metres.</param>
    /// <param name="rotation">New spawn rotation.</param>
    public void SetSpawn(Vector3 position, Vector3 rotation)
    {
        _spawnPosition = position;
        _spawnRotation = rotation;
        if (_body is not null)
        {
            _body.Position = position;
            _body.Rotation = rotation;
            _body.Velocity = Vector3.Zero;
        }
    }

    /// <summary>Restores this duelist to its initial encounter state.</summary>
    public void Reset()
    {
        if (_body is null || _combat is null || _ai is null)
        {
            return;
        }

        _combat = new CombatStateMachine(_weapon);
        _ai.Reset();
        _currentMove = default;
        _hasCurrentMove = false;
        _hitDone = false;
        _body.Position = _spawnPosition;
        _body.Rotation = _spawnRotation;
        _body.Velocity = Vector3.Zero;
        _body.Visible = true;
        _body.CollisionLayer = 2;
        _rig?.ResetPose();
    }

    public override void _ExitTree()
    {
        _ai?.ReleaseToken();
        _combat = null;
        _ai = null;
    }

    private bool CanTick(CombatStateMachine targetCombat)
    {
        return _combat is not null && _ai is not null && _body is not null && _target is not null
            && GodotObject.IsInstanceValid(_target) && targetCombat.Health > 0.0f;
    }

    private void ApplyCommand(DuelistCommand command)
    {
        if (_combat is null || _ai is null)
        {
            return;
        }

        switch (command.Action)
        {
            case DuelistAction.Attack:
                ApplyAttack(command.MoveIndex);
                break;
            case DuelistAction.Block:
                ApplyBlock(command.MoveIndex);
                break;
            case DuelistAction.ReleaseBlock:
                _combat.SetBlock(CombatDirection.None, false);
                break;
            case DuelistAction.Parry:
                _combat.TryParry();
                break;
            default:
                break;
        }
    }

    private void ApplyAttack(int index)
    {
        if (_combat is null || _ai is null || index < 0 || index >= _attacks.Length)
        {
            return;
        }

        AttackMoveContract move = _attacks[index];
        if (_combat.TryAttack(move))
        {
            _currentMove = move;
            _hasCurrentMove = true;
            _hitDone = false;
        }
        else
        {
            _ai.ReleaseToken();
        }
    }

    private void ApplyBlock(int index)
    {
        if (_combat is null || index < 0 || index >= _blocks.Length)
        {
            return;
        }

        _combat.TryBlock(_blocks[index], true);
    }

    private void MoveBody(DuelistCommand command, float delta)
    {
        if (_body is null || _combat is null)
        {
            return;
        }

        Vector3 horizontal = Vector3.Zero;
        CombatPhase phase = _combat.Snapshot.Phase;
        if (command.Action == DuelistAction.Move
            && (phase == CombatPhase.Idle || phase == CombatPhase.Blocking))
        {
            Vector3 commandDirection = new(command.MoveX, 0.0f, command.MoveY);
            if (commandDirection.LengthSquared() > 0.0001f)
            {
                horizontal = commandDirection.Normalized() * 2.2f;
            }
        }

        float vertical = _body.IsOnFloor() ? 0.0f : _body.Velocity.Y - (9.8f * delta);
        _body.Velocity = new Vector3(horizontal.X, vertical, horizontal.Z);
        _body.MoveAndSlide();
    }

    private void ResolveActiveHit(CombatStateMachine targetCombat)
    {
        if (_combat is null || _body is null || _target is null || !_hasCurrentMove || _hitDone
            || !_combat.CanActiveHit)
        {
            return;
        }

        float distance = MathF.Max(0.0f, (_target.GlobalPosition - _body.GlobalPosition).Length() - 0.35f);
        ulong targetId = (ulong)_target.GetInstanceId();
        CombatHitResult hit = _combat.TryResolveOutgoingHit(targetId, distance);
        if (hit.Outcome != CombatOutcome.Hit)
        {
            return;
        }

        _hitDone = true;
        CombatResolution resolution = targetCombat.ResolveIncomingAttack(
            _currentMove,
            hit.Damage,
            hit.PostureDamage
        );
        if (resolution.Outcome == CombatOutcome.Parried && _combat is not null)
        {
            _combat.ApplyPostureDamage(resolution.AttackerPostureDamage);
        }
    }
}
