namespace BladesOfTheDeccan.Core.Combat;

using System;
using System.Numerics;
using BladesOfTheDeccan.Core.Contracts;

/// <summary>Deterministic, allocation-free duelist decisions for 1v1 and group sparring.</summary>
public sealed class DuelistAI
{
    private readonly AttackMoveContract[] _attacks;
    private readonly AttackMoveContract[] _blocks;
    private readonly AttackTokenCoordinator _tokens;
    private readonly float _preferredRange;
    private readonly float _spacingRange;
    private readonly float _reactionSeconds;
    private readonly float _attackCooldownSeconds;
    private float _cooldown;
    private float _blockRemaining;
    private float _parryCooldown;
    private int _attackCursor = -1;
    private int _guardCursor = -1;
    private int _blockIndex;
    private ulong _tokenHolder;
    private bool _hasToken;

    /// <summary>Creates a duelist brain using immutable move arrays and a shared token coordinator.</summary>
    /// <param name="attacks">Attack move resources, including any red unblockable moves.</param>
    /// <param name="blocks">Directional guard move resources.</param>
    /// <param name="tokens">Shared group attack-token coordinator.</param>
    /// <param name="preferredRange">Preferred attacking distance in meters.</param>
    /// <param name="spacingRange">Distance at which the duelist closes in.</param>
    /// <param name="reactionSeconds">Minimum guard reaction duration.</param>
    /// <param name="attackCooldownSeconds">Delay between attacks by this duelist.</param>
    public DuelistAI(
        AttackMoveContract[] attacks,
        AttackMoveContract[] blocks,
        AttackTokenCoordinator tokens,
        float preferredRange = 1.35f,
        float spacingRange = 2.20f,
        float reactionSeconds = 0.18f,
        float attackCooldownSeconds = 0.65f
    )
    {
        ValidateMoves(attacks, nameof(attacks));
        ValidateMoves(blocks, nameof(blocks));
        ArgumentNullException.ThrowIfNull(tokens);
        ValidatePositive(preferredRange, nameof(preferredRange));
        ValidatePositive(spacingRange, nameof(spacingRange));
        ValidateNonNegative(reactionSeconds, nameof(reactionSeconds));
        ValidatePositive(attackCooldownSeconds, nameof(attackCooldownSeconds));
        if (spacingRange < preferredRange)
        {
            throw new ArgumentException("Spacing range must be at least the preferred range.", nameof(spacingRange));
        }

        _attacks = attacks;
        _blocks = blocks;
        _tokens = tokens;
        _preferredRange = preferredRange;
        _spacingRange = spacingRange;
        _reactionSeconds = reactionSeconds;
        _attackCooldownSeconds = attackCooldownSeconds;
    }

    /// <summary>Gets whether this duelist currently owns an attack token.</summary>
    public bool HasAttackToken => _hasToken;

    /// <summary>Computes one deterministic command without allocating.</summary>
    /// <param name="input">Current combat and spatial information.</param>
    /// <returns>A value-type command for the Godot adapter.</returns>
    public DuelistCommand Update(DuelistAIInput input)
    {
        ValidateInput(input);
        _cooldown = MathF.Max(0.0f, _cooldown - input.DeltaSeconds);
        _blockRemaining = MathF.Max(0.0f, _blockRemaining - input.DeltaSeconds);
        _parryCooldown = MathF.Max(0.0f, _parryCooldown - input.DeltaSeconds);
        if (_hasToken && ReleasesToken(input.Self.Phase))
        {
            ReleaseToken();
        }

        if (!input.HasTarget || input.Self.Phase == CombatPhase.Defeated
            || input.Self.Phase == CombatPhase.PostureBroken)
        {
            ReleaseToken();
            return None();
        }

        if (input.Self.Phase == CombatPhase.Windup || input.Self.Phase == CombatPhase.Active
            || input.Self.Phase == CombatPhase.Hitstop || input.Self.Phase == CombatPhase.Recovery)
        {
            return None();
        }

        if (TryThreatResponse(input, out DuelistCommand threat))
        {
            return threat;
        }

        if (input.Self.Phase == CombatPhase.Blocking)
        {
            return _blockRemaining > 0.0f ? GuardCommand(_blockIndex) : ReleaseBlock();
        }

        if (TrySpacing(input, out DuelistCommand spacing))
        {
            return spacing;
        }

        if (TryAttack(input, out DuelistCommand attack))
        {
            return attack;
        }

        return TryGuard();
    }

    /// <summary>Releases this duelist's token without resetting its other state.</summary>
    public void ReleaseToken()
    {
        if (!_hasToken)
        {
            return;
        }

        _tokens.Release(_tokenHolder);
        _hasToken = false;
        _tokenHolder = 0;
    }

    /// <summary>Resets AI timers, move cursors, and token ownership for a fresh encounter.</summary>
    public void Reset()
    {
        ReleaseToken();
        _cooldown = 0.0f;
        _blockRemaining = 0.0f;
        _parryCooldown = 0.0f;
        _attackCursor = -1;
        _guardCursor = -1;
        _blockIndex = 0;
    }

    private bool TryThreatResponse(DuelistAIInput input, out DuelistCommand command)
    {
        command = None();
        if (input.Target.Phase != CombatPhase.Windup && input.Target.Phase != CombatPhase.Active)
        {
            return false;
        }

        if (input.Self.StreamlinedGuard)
        {
            if (input.Target.Phase != CombatPhase.Windup || _parryCooldown > 0.0f
                || input.Target.PhaseRemainingSeconds > _reactionSeconds)
            {
                return true;
            }

            _parryCooldown = _reactionSeconds + 0.12f;
            command = ParryCommand();
            return true;
        }

        int index = FindBlock(input.Target.Direction);
        if (index < 0)
        {
            return false;
        }

        _blockIndex = index;
        _blockRemaining = _reactionSeconds + 0.12f;
        command = GuardCommand(index);
        return true;
    }

    private bool TrySpacing(DuelistAIInput input, out DuelistCommand command)
    {
        command = None();
        if (input.DistanceMeters > _spacingRange)
        {
            command = MoveCommand(input.TowardTarget, 1.0f);
            return true;
        }

        if (input.DistanceMeters >= _preferredRange * 0.65f)
        {
            return false;
        }

        command = MoveCommand(input.TowardTarget, -1.0f);
        return true;
    }

    private bool TryAttack(DuelistAIInput input, out DuelistCommand command)
    {
        command = None();
        if (_cooldown > 0.0f || !_tokens.TryAcquire(input.DuelistId))
        {
            return false;
        }

        _hasToken = true;
        _tokenHolder = input.DuelistId;
        _cooldown = _attackCooldownSeconds;
        _attackCursor = (_attackCursor + 1) % _attacks.Length;
        AttackMoveContract move = _attacks[_attackCursor];
        command = new DuelistCommand(
            DuelistAction.Attack,
            _attackCursor,
            move.Direction,
            0.0f,
            0.0f
        );
        return true;
    }

    private DuelistCommand TryGuard()
    {
        if (_blockRemaining <= 0.0f)
        {
            _guardCursor = (_guardCursor + 1) % _blocks.Length;
            _blockIndex = _guardCursor;
            _blockRemaining = _reactionSeconds + 0.12f;
        }

        return GuardCommand(_blockIndex);
    }

    private DuelistCommand GuardCommand(int index)
    {
        AttackMoveContract move = _blocks[index];
        return new DuelistCommand(DuelistAction.Block, index, move.Direction, 0.0f, 0.0f);
    }

    private int FindBlock(CombatDirection direction)
    {
        for (int index = 0; index < _blocks.Length; index++)
        {
            if (_blocks[index].Direction == direction)
            {
                return index;
            }
        }

        return -1;
    }

    private static DuelistCommand MoveCommand(Vector2 towardTarget, float sign)
    {
        Vector2 direction = towardTarget.LengthSquared() > 0.0001f
            ? Vector2.Normalize(towardTarget)
            : Vector2.UnitY;
        return new DuelistCommand(
            DuelistAction.Move,
            -1,
            CombatDirection.None,
            direction.X * sign,
            direction.Y * sign
        );
    }

    private static DuelistCommand None() => new(
        DuelistAction.None,
        -1,
        CombatDirection.None,
        0.0f,
        0.0f
    );

    private static DuelistCommand ReleaseBlock() => new(
        DuelistAction.ReleaseBlock,
        -1,
        CombatDirection.None,
        0.0f,
        0.0f
    );

    private static DuelistCommand ParryCommand() => new(
        DuelistAction.Parry,
        -1,
        CombatDirection.None,
        0.0f,
        0.0f
    );

    private static bool ReleasesToken(CombatPhase phase) =>
        phase == CombatPhase.Recovery || phase == CombatPhase.Idle
        || phase == CombatPhase.PostureBroken || phase == CombatPhase.Defeated;

    private static void ValidateMoves(AttackMoveContract[] moves, string name)
    {
        ArgumentNullException.ThrowIfNull(moves);
        if (moves.Length == 0)
        {
            throw new ArgumentException("At least one move is required.", name);
        }
    }

    private static void ValidateInput(DuelistAIInput input)
    {
        ValidateNonNegative(input.DistanceMeters, nameof(input.DistanceMeters));
        ValidateNonNegative(input.DeltaSeconds, nameof(input.DeltaSeconds));
        if (!float.IsFinite(input.TowardTarget.X) || !float.IsFinite(input.TowardTarget.Y))
        {
            throw new ArgumentOutOfRangeException(nameof(input));
        }
    }

    private static void ValidatePositive(float value, string name)
    {
        if (!float.IsFinite(value) || value <= 0.0f)
        {
            throw new ArgumentOutOfRangeException(name);
        }
    }

    private static void ValidateNonNegative(float value, string name)
    {
        if (!float.IsFinite(value) || value < 0.0f)
        {
            throw new ArgumentOutOfRangeException(name);
        }
    }
}
