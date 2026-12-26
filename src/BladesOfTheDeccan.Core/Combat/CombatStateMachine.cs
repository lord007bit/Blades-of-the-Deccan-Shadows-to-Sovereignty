namespace BladesOfTheDeccan.Core.Combat;

using System;
using System.Numerics;
using BladesOfTheDeccan.Core.Contracts;
using BladesOfTheDeccan.Core.Events;
using BladesOfTheDeccan.Core.Mounting;

/// <summary>
/// Deterministic, engine-independent Mardani Khel combat state machine.
/// Godot adapters supply frame data and resolve physics hits; this type owns the rules.
/// </summary>
public sealed class CombatStateMachine
{
    private const int HitTargetCapacity = 8;

    private readonly WeaponContract _weapon;
    private readonly CombatTuning _tuning;
    private readonly IMountController? _mount;
    private readonly ICoreEventBus? _events;
    private readonly ulong[] _hitTargetIds = new ulong[HitTargetCapacity];

    private CombatPhase _phase = CombatPhase.Idle;
    private CombatPhase _phaseBeforeHitstop = CombatPhase.Idle;
    private AttackMoveContract _move;
    private bool _hasMove;
    private CombatDirection _direction = CombatDirection.None;
    private float _phaseRemaining;
    private float _health;
    private float _posture;
    private float _momentum;
    private bool _blockHeld;
    private CombatDirection _blockDirection = CombatDirection.None;
    private bool _streamlinedGuard;
    private float _parryRemaining;
    private float _postureBreakRemaining;
    private float _hitstopRemaining;
    private int _hitTargetCount;

    /// <summary>Creates a combat state machine with full health and posture.</summary>
    /// <param name="weapon">Immutable weapon frame data.</param>
    /// <param name="tuning">Optional defensive and momentum tuning.</param>
    /// <param name="mount">Optional engine-independent mount seam.</param>
    /// <param name="events">Optional synchronous Core event bus.</param>
    public CombatStateMachine(
        WeaponContract weapon,
        CombatTuning? tuning = null,
        IMountController? mount = null,
        ICoreEventBus? events = null
    )
    {
        ValidateWeapon(weapon);
        _weapon = weapon;
        _tuning = tuning ?? CombatTuning.Default;
        ValidateTuning(_tuning);
        _mount = mount;
        _events = events;
        _health = _tuning.MaxHealth;
        _posture = 0.0f;
    }

    /// <summary>Gets the current value-type snapshot.</summary>
    public CombatSnapshot Snapshot => new(
        _phase,
        _direction,
        _phaseRemaining,
        _health,
        _posture,
        _tuning.MaxPosture,
        _momentum,
        _blockHeld,
        _streamlinedGuard,
        _hitstopRemaining
    );

    /// <summary>Gets current health.</summary>
    public float Health => _health;

    /// <summary>Gets current posture pressure.</summary>
    public float Posture => _posture;

    /// <summary>Gets current footwork momentum.</summary>
    public float Momentum => _momentum;

    /// <summary>Gets the retained mount seam, if one was supplied.</summary>
    public IMountController? MountController => _mount;

    /// <summary>Gets whether active frames can currently register a hit.</summary>
    public bool CanActiveHit => _phase == CombatPhase.Active && _hitstopRemaining <= 0.0f;

    /// <summary>Updates normalized footwork momentum without allocating.</summary>
    /// <param name="input">Clamped movement direction in the X/Y plane.</param>
    /// <param name="deltaSeconds">Elapsed simulation time.</param>
    public void SetMovement(Vector2 input, float deltaSeconds)
    {
        ValidateDelta(deltaSeconds);
        if (_phase == CombatPhase.Defeated)
        {
            return;
        }

        float multiplier = _mount?.GetLocomotionMultiplier() ?? 1.0f;
        if (float.IsNaN(multiplier) || float.IsInfinity(multiplier) || multiplier <= 0.0f)
        {
            throw new InvalidOperationException("IMountController must return a positive finite multiplier.");
        }

        float target = MathF.Min(1.0f, input.Length() * multiplier);
        float ramp = target > _momentum
            ? _tuning.MomentumRampSeconds
            : _tuning.MomentumDecaySeconds;
        float step = deltaSeconds / MathF.Max(0.001f, ramp);
        float difference = target - _momentum;
        _momentum += Math.Clamp(difference, -step, step);
    }

    /// <summary>Enables or disables Streamlined Guard accessibility mode.</summary>
    /// <param name="enabled">True selects timing parries instead of directional blocking.</param>
    public void SetStreamlinedGuard(bool enabled)
    {
        _streamlinedGuard = enabled;
        if (enabled)
        {
            _blockHeld = false;
            _blockDirection = CombatDirection.None;
            if (_phase == CombatPhase.Blocking)
            {
                _phase = CombatPhase.Idle;
                _phaseRemaining = 0.0f;
            }
        }
    }

    /// <summary>Sets the held directional guard.</summary>
    /// <param name="direction">Direction to guard.</param>
    /// <param name="held">Whether the guard button is held.</param>
    public void SetBlock(CombatDirection direction, bool held)
    {
        if (held)
        {
            ValidateDirection(direction);
        }
        else if (direction != CombatDirection.None && !Enum.IsDefined(direction))
        {
            throw new ArgumentOutOfRangeException(nameof(direction));
        }

        if (_streamlinedGuard || _phase == CombatPhase.Defeated)
        {
            _blockHeld = false;
            _blockDirection = CombatDirection.None;
            return;
        }

        if (!held)
        {
            _blockHeld = false;
            _blockDirection = CombatDirection.None;
            if (_phase == CombatPhase.Blocking)
            {
                _phase = CombatPhase.Idle;
                _phaseRemaining = 0.0f;
            }
            return;
        }

        if (_phase != CombatPhase.Idle && _phase != CombatPhase.Blocking)
        {
            return;
        }

        _blockHeld = true;
        _blockDirection = direction;
        _phase = CombatPhase.Blocking;
        _phaseRemaining = 0.0f;
    }

    /// <summary>Starts a timing parry window when the combatant is ready.</summary>
    /// <returns>True when the parry window started.</returns>
    public bool TryParry()
    {
        if (_phase != CombatPhase.Idle && _phase != CombatPhase.Blocking)
        {
            return false;
        }

        if (_hitstopRemaining > 0.0f)
        {
            return false;
        }

        _parryRemaining = _weapon.ParryWindowSeconds;
        return _parryRemaining > 0.0f;
    }

    /// <summary>Sets a data-driven directional guard.</summary>
    /// <param name="move">Block move resource data.</param>
    /// <param name="held">Whether the guard is held.</param>
    /// <returns>True when the requested guard is active.</returns>
    public bool TryBlock(AttackMoveContract move, bool held)
    {
        ValidateMove(move);
        if (!move.IsBlock)
        {
            throw new ArgumentException("TryBlock requires a block move resource.", nameof(move));
        }

        SetBlock(move.Direction, held);
        return held && _blockHeld && _blockDirection == move.Direction;
    }

    /// <summary>Starts an attack from immutable move data.</summary>
    /// <param name="move">Directional attack frame data.</param>
    /// <returns>True when the attack started.</returns>
    public bool TryAttack(AttackMoveContract move)
    {
        ValidateMove(move);
        if (move.IsBlock)
        {
            throw new ArgumentException("TryAttack requires an attack move resource.", nameof(move));
        }

        if (_phase != CombatPhase.Idle && _phase != CombatPhase.Blocking)
        {
            return false;
        }

        if (_phase == CombatPhase.PostureBroken || _phase == CombatPhase.Defeated || _hitstopRemaining > 0.0f)
        {
            return false;
        }

        _move = move;
        _hasMove = true;
        _direction = move.Direction;
        _phase = CombatPhase.Windup;
        _phaseRemaining = PositiveOrWeapon(move.WindupSeconds, _weapon.WindupSeconds);
        _blockHeld = false;
        _blockDirection = CombatDirection.None;
        _parryRemaining = 0.0f;
        _hitTargetCount = 0;
        Publish(CombatEventType.AttackStarted);
        return true;
    }

    /// <summary>Advances combat timers by a fixed simulation step.</summary>
    /// <param name="deltaSeconds">Elapsed simulation time.</param>
    public void Tick(float deltaSeconds)
    {
        ValidateDelta(deltaSeconds);
        if (deltaSeconds == 0.0f || _phase == CombatPhase.Defeated)
        {
            return;
        }

        if (_hitstopRemaining > 0.0f)
        {
            _hitstopRemaining = MathF.Max(0.0f, _hitstopRemaining - deltaSeconds);
            if (_hitstopRemaining == 0.0f)
            {
                _phase = _phaseBeforeHitstop;
                Publish(CombatEventType.HitstopEnded, _phaseRemaining);
            }
            return;
        }

        if (_phase == CombatPhase.PostureBroken)
        {
            _postureBreakRemaining = MathF.Max(0.0f, _postureBreakRemaining - deltaSeconds);
            _phaseRemaining = _postureBreakRemaining;
            if (_postureBreakRemaining == 0.0f)
            {
                _posture = 0.0f;
                _phase = CombatPhase.Idle;
                _phaseRemaining = 0.0f;
                _direction = CombatDirection.None;
            }
            return;
        }

        if (_parryRemaining > 0.0f)
        {
            _parryRemaining = MathF.Max(0.0f, _parryRemaining - deltaSeconds);
        }

        AdvancePhaseTimers(deltaSeconds);
    }

    private void AdvancePhaseTimers(float deltaSeconds)
    {
        float remaining = deltaSeconds;
        int transitions = 0;
        while (remaining > 0.0f && transitions++ < 8)
        {
            if (_phase == CombatPhase.Idle || _phase == CombatPhase.Blocking)
            {
                return;
            }

            if (_phaseRemaining > remaining)
            {
                _phaseRemaining -= remaining;
                return;
            }

            remaining -= MathF.Max(0.0f, _phaseRemaining);
            AdvancePhase();
            if (_phase == CombatPhase.Idle || _phase == CombatPhase.Blocking)
            {
                return;
            }
        }
    }

    /// <summary>Resolves an incoming attack against guard, parry, posture, and health rules.</summary>
    /// <param name="move">Incoming attack move data.</param>
    /// <param name="damage">Base incoming health damage.</param>
    /// <param name="postureDamage">Base incoming posture damage.</param>
    /// <returns>A value-type defensive resolution.</returns>
    public CombatResolution ResolveIncomingAttack(
        AttackMoveContract move,
        float damage,
        float postureDamage
    )
    {
        ValidateMove(move);
        ValidateNonNegative(damage, nameof(damage));
        ValidateNonNegative(postureDamage, nameof(postureDamage));
        CombatTelegraph telegraph = CombatTelegraph.FromMove(move);

        if (_phase == CombatPhase.Defeated || _hitstopRemaining > 0.0f)
        {
            return new CombatResolution(
                CombatOutcome.Ignored,
                0.0f,
                0.0f,
                0.0f,
                0.0f,
                telegraph
            );
        }

        if (_phase == CombatPhase.PostureBroken)
        {
            return ApplyIncoming(damage, postureDamage, CombatOutcome.Hit, telegraph);
        }

        if (!move.IsBlockable)
        {
            return ApplyIncoming(damage, postureDamage, CombatOutcome.Unblockable, telegraph);
        }

        if (move.IsParryable && _parryRemaining > 0.0f)
        {
            _parryRemaining = 0.0f;
            float reflectedPosture = postureDamage * 1.5f;
            EnterHitstop(_tuning.ParryHitstopSeconds);
            Publish(CombatEventType.Parried, reflectedPosture);
            return new CombatResolution(
                CombatOutcome.Parried,
                0.0f,
                0.0f,
                reflectedPosture,
                _tuning.ParryHitstopSeconds,
                telegraph
            );
        }

        if (_blockHeld && !_streamlinedGuard && _blockDirection == move.Direction)
        {
            return ResolveBlockedIncoming(damage, postureDamage, telegraph);
        }

        return ApplyIncoming(damage, postureDamage, CombatOutcome.Hit, telegraph);
    }

    /// <summary>Resolves one target during the active frames of the current attack.</summary>
    /// <param name="targetId">Stable engine-independent target identifier.</param>
    /// <param name="distanceMeters">Distance from the attacker to the target.</param>
    /// <returns>Damage, posture, hitstop, and deduplication result.</returns>
    public CombatHitResult TryResolveOutgoingHit(ulong targetId, float distanceMeters)
    {
        ValidateNonNegative(distanceMeters, nameof(distanceMeters));
        if (!CanActiveHit || !_hasMove || distanceMeters > _weapon.ReachMeters)
        {
            return new CombatHitResult(
                CombatOutcome.Miss,
                targetId,
                0.0f,
                0.0f,
                0.0f,
                _direction,
                _momentum
            );
        }

        if (WasHit(targetId))
        {
            return new CombatHitResult(
                CombatOutcome.Ignored,
                targetId,
                0.0f,
                0.0f,
                0.0f,
                _direction,
                _momentum
            );
        }

        if (_hitTargetCount >= HitTargetCapacity)
        {
            return new CombatHitResult(
                CombatOutcome.Ignored,
                targetId,
                0.0f,
                0.0f,
                0.0f,
                _direction,
                _momentum
            );
        }

        _hitTargetIds[_hitTargetCount++] = targetId;
        float damageBonus = 1.0f + (_tuning.MaxMomentumDamageBonus * _momentum * _weapon.MomentumDamageScale);
        float postureBonus = 1.0f + (_tuning.MaxMomentumPostureBonus * _momentum * _weapon.MomentumPostureScale);
        float damage = _weapon.Damage * _move.DamageMultiplier * damageBonus;
        float posture = _weapon.PostureDamage * _move.PostureMultiplier * postureBonus;
        float hitstop = _move.HitstopSeconds > 0.0f ? _move.HitstopSeconds : _tuning.HitstopSeconds;
        EnterHitstop(hitstop);
        Publish(CombatEventType.HitLanded, damage, targetId);
        return new CombatHitResult(
            CombatOutcome.Hit,
            targetId,
            damage,
            posture,
            hitstop,
            _direction,
            _momentum
        );
    }

    /// <summary>Gets the gold/red/neutral telegraph for a move.</summary>
    /// <param name="move">Move data to inspect.</param>
    /// <returns>Immutable telegraph data.</returns>
    public static CombatTelegraph GetTelegraph(AttackMoveContract move) => CombatTelegraph.FromMove(move);

    /// <summary>Applies posture pressure reflected by a successful parry.</summary>
    /// <param name="postureDamage">Non-negative posture pressure to apply to this combatant.</param>
    public void ApplyPostureDamage(float postureDamage)
    {
        ValidateNonNegative(postureDamage, nameof(postureDamage));
        if (postureDamage <= 0.0f || _phase == CombatPhase.Defeated
            || _phase == CombatPhase.PostureBroken)
        {
            return;
        }

        _posture = MathF.Min(_tuning.MaxPosture, _posture + postureDamage);
        if (_posture < _tuning.MaxPosture)
        {
            return;
        }

        bool wasHitstop = _phase == CombatPhase.Hitstop;
        float hitstopRemaining = _hitstopRemaining;
        BreakPosture();
        if (wasHitstop)
        {
            _phase = CombatPhase.Hitstop;
            _phaseBeforeHitstop = CombatPhase.PostureBroken;
            _hitstopRemaining = hitstopRemaining;
        }
        else
        {
            EnterHitstop(_tuning.HitstopSeconds);
        }
    }

    /// <summary>Resets health, posture, momentum, and the current action.</summary>
    public void Reset()
    {
        _phase = CombatPhase.Idle;
        _phaseBeforeHitstop = CombatPhase.Idle;
        _hasMove = false;
        _direction = CombatDirection.None;
        _phaseRemaining = 0.0f;
        _health = _tuning.MaxHealth;
        _posture = 0.0f;
        _momentum = 0.0f;
        _blockHeld = false;
        _blockDirection = CombatDirection.None;
        _parryRemaining = 0.0f;
        _postureBreakRemaining = 0.0f;
        _hitstopRemaining = 0.0f;
        _hitTargetCount = 0;
    }

    private static void ValidateWeapon(WeaponContract weapon)
    {
        if (string.IsNullOrWhiteSpace(weapon.Id))
        {
            throw new ArgumentException("Weapon id is required.", nameof(weapon));
        }

        ValidatePositive(weapon.Damage, nameof(weapon));
        ValidatePositive(weapon.ReachMeters, nameof(weapon));
        ValidateNonNegative(weapon.WindupSeconds, nameof(weapon));
        ValidateNonNegative(weapon.ActiveSeconds, nameof(weapon));
        ValidateNonNegative(weapon.RecoverySeconds, nameof(weapon));
        ValidateNonNegative(weapon.PostureDamage, nameof(weapon));
        ValidatePositive(weapon.BlockStability, nameof(weapon));
        ValidatePositive(weapon.ParryWindowSeconds, nameof(weapon));
        ValidateNonNegative(weapon.MomentumDamageScale, nameof(weapon));
        ValidateNonNegative(weapon.MomentumPostureScale, nameof(weapon));
    }

    private static void ValidateTuning(CombatTuning tuning)
    {
        ValidatePositive(tuning.MaxHealth, nameof(tuning));
        ValidatePositive(tuning.MaxPosture, nameof(tuning));
        ValidatePositive(tuning.ParryWindowSeconds, nameof(tuning));
        ValidateNonNegative(tuning.BlockDamageMultiplier, nameof(tuning));
        ValidateNonNegative(tuning.BlockPostureMultiplier, nameof(tuning));
        ValidatePositive(tuning.PostureBreakSeconds, nameof(tuning));
        ValidateNonNegative(tuning.HitstopSeconds, nameof(tuning));
        ValidateNonNegative(tuning.ParryHitstopSeconds, nameof(tuning));
        ValidatePositive(tuning.MomentumRampSeconds, nameof(tuning));
        ValidatePositive(tuning.MomentumDecaySeconds, nameof(tuning));
        ValidateNonNegative(tuning.MaxMomentumDamageBonus, nameof(tuning));
        ValidateNonNegative(tuning.MaxMomentumPostureBonus, nameof(tuning));
    }

    private static void ValidateMove(AttackMoveContract move)
    {
        ValidateDirection(move.Direction);
        if (string.IsNullOrWhiteSpace(move.Id))
        {
            throw new ArgumentException("Attack move id is required.", nameof(move));
        }

        ValidateNonNegative(move.DamageMultiplier, nameof(move));
        ValidateNonNegative(move.PostureMultiplier, nameof(move));
        ValidateNonNegative(move.WindupSeconds, nameof(move));
        ValidateNonNegative(move.ActiveSeconds, nameof(move));
        ValidateNonNegative(move.RecoverySeconds, nameof(move));
        ValidateNonNegative(move.HitstopSeconds, nameof(move));
    }

    private static void ValidateDirection(CombatDirection direction)
    {
        if (direction == CombatDirection.None || !Enum.IsDefined(direction))
        {
            throw new ArgumentOutOfRangeException(nameof(direction), "A directional attack or block is required.");
        }
    }

    private static void ValidateDelta(float deltaSeconds)
    {
        if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds) || deltaSeconds < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
        }
    }

    private static void ValidatePositive(float value, string name)
    {
        if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0.0f)
        {
            throw new ArgumentOutOfRangeException(name, "Value must be positive and finite.");
        }
    }

    private static void ValidateNonNegative(float value, string name)
    {
        if (float.IsNaN(value) || float.IsInfinity(value) || value < 0.0f)
        {
            throw new ArgumentOutOfRangeException(name, "Value must be non-negative and finite.");
        }
    }

    private static float PositiveOrWeapon(float moveValue, float weaponValue) =>
        moveValue > 0.0f ? moveValue : MathF.Max(0.001f, weaponValue);

    private void AdvancePhase()
    {
        switch (_phase)
        {
            case CombatPhase.Windup:
                _phase = CombatPhase.Active;
                _phaseRemaining = PositiveOrWeapon(_move.ActiveSeconds, _weapon.ActiveSeconds);
                Publish(CombatEventType.AttackActivated);
                break;
            case CombatPhase.Active:
                _phase = CombatPhase.Recovery;
                _phaseRemaining = PositiveOrWeapon(_move.RecoverySeconds, _weapon.RecoverySeconds);
                break;
            case CombatPhase.Recovery:
                _phase = CombatPhase.Idle;
                _phaseRemaining = 0.0f;
                _hasMove = false;
                Publish(CombatEventType.AttackRecovered);
                _direction = CombatDirection.None;
                break;
            default:
                _phase = CombatPhase.Idle;
                _phaseRemaining = 0.0f;
                break;
        }
    }

    private CombatResolution ResolveBlockedIncoming(
        float damage,
        float postureDamage,
        CombatTelegraph telegraph
    )
    {
        float stability = MathF.Max(0.1f, _weapon.BlockStability);
        float blockedDamage = damage * _tuning.BlockDamageMultiplier / stability;
        float blockedPosture = postureDamage * _tuning.BlockPostureMultiplier / stability;
        return ApplyIncoming(blockedDamage, blockedPosture, CombatOutcome.Blocked, telegraph);
    }

    private CombatResolution ApplyIncoming(
        float damage,
        float postureDamage,
        CombatOutcome requestedOutcome,
        CombatTelegraph telegraph
    )
    {
        _health = MathF.Max(0.0f, _health - damage);
        _posture = MathF.Min(_tuning.MaxPosture, _posture + postureDamage);
        CombatOutcome outcome = requestedOutcome;
        float hitstop = 0.0f;

        if (_health <= 0.0f)
        {
            _phase = CombatPhase.Defeated;
            _blockHeld = false;
            _parryRemaining = 0.0f;
            hitstop = _tuning.HitstopSeconds;
            EnterHitstop(hitstop);
            Publish(CombatEventType.HitLanded, damage);
        }
        else if (_posture >= _tuning.MaxPosture)
        {
            BreakPosture();
            outcome = CombatOutcome.PostureBreak;
            hitstop = _tuning.HitstopSeconds;
            EnterHitstop(hitstop);
        }
        else
        {
            hitstop = outcome == CombatOutcome.Blocked ? 0.03f : _tuning.HitstopSeconds;
            EnterHitstop(hitstop);
            if (outcome == CombatOutcome.Blocked)
            {
                Publish(CombatEventType.Blocked, damage);
            }
            else
            {
                Publish(CombatEventType.HitLanded, damage);
            }
        }

        return new CombatResolution(outcome, damage, postureDamage, 0.0f, hitstop, telegraph);
    }

    private void BreakPosture()
    {
        _phase = CombatPhase.PostureBroken;
        _postureBreakRemaining = _tuning.PostureBreakSeconds;
        _phaseRemaining = _postureBreakRemaining;
        _blockHeld = false;
        _blockDirection = CombatDirection.None;
        _parryRemaining = 0.0f;
        Publish(CombatEventType.PostureBroken, _tuning.MaxPosture);
    }

    private void EnterHitstop(float duration)
    {
        if (duration <= 0.0f || _phase == CombatPhase.Hitstop)
        {
            return;
        }

        _phaseBeforeHitstop = _phase;
        _phase = CombatPhase.Hitstop;
        _hitstopRemaining = duration;
        Publish(CombatEventType.HitstopStarted, duration);
    }

    private bool WasHit(ulong targetId)
    {
        for (int index = 0; index < _hitTargetCount; index++)
        {
            if (_hitTargetIds[index] == targetId)
            {
                return true;
            }
        }

        return false;
    }

    private void Publish(CombatEventType type, float value = 0.0f, ulong targetId = 0)
    {
        _events?.Publish(new CombatEvent(type, _direction, value, targetId));
    }
}
