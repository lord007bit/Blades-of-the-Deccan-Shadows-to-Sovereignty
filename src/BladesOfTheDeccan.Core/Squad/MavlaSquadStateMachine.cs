namespace BladesOfTheDeccan.Core.Squad;

using System;
using System.Numerics;
using BladesOfTheDeccan.Core.Audio;
using BladesOfTheDeccan.Core.Combat;
using BladesOfTheDeccan.Core.Events;
using BladesOfTheDeccan.Core.Stealth;

/// <summary>
/// Deterministic four-command Mavla squad rules with reusable formation, exposure,
/// acoustic, perception, and order storage. Godot adapters own all engine objects.
/// </summary>
public sealed class MavlaSquadStateMachine
{
    /// <summary>Seconds between coordinated ranged salvos.</summary>
    public const float VolleyIntervalSeconds = 1.25f;

    private const int AcousticCapacity = 16;
    private const float StealthExposureThreshold = 0.65f;
    private const float AcousticHoldFireThreshold = 0.45f;

    private readonly MavlaFormationAnchor[] _anchors;
    private readonly float[] _exposure;
    private readonly AcousticEvent[] _acousticEvents = new AcousticEvent[AcousticCapacity];
    private readonly GuardPerceptionInput[]? _perceptionInputs;
    private readonly LightRegistry? _lights;
    private readonly AcousticBus? _acoustics;
    private readonly GuardPerceptionSystem? _perception;
    private readonly AttackTokenCoordinator? _attackTokens;
    private readonly ICoreEventBus? _events;
    private readonly MavlaOrderBus _orders;

    private MavlaCommand _command = MavlaCommand.HoldChokepoint;
    private MavlaSquadPhase _phase = MavlaSquadPhase.Holding;
    private Vector3 _anchor = Vector3.Zero;
    private Vector3 _direction = -Vector3.UnitZ;
    private Vector3 _targetZone = -Vector3.UnitZ * 12.0f;
    private ulong _revision;
    private int _salvoCount;
    private float _volleyRemaining = VolleyIntervalSeconds;
    private float _phaseRemaining;
    private bool _compromised;

    /// <summary>Creates a squad with fixed-capacity simulation storage.</summary>
    /// <param name="unitCount">Number of squad members; four is the standard Mavla squad.</param>
    /// <param name="lights">Optional Wave 3 analytical light registry.</param>
    /// <param name="acoustics">Optional Wave 3 acoustic event bus.</param>
    /// <param name="attackTokens">Optional Wave 2 shared attack-token coordinator.</param>
    /// <param name="orders">Optional tactical order bus; a fixed bus is created when omitted.</param>
    /// <param name="perception">Optional Wave 3 guard perception group.</param>
    /// <param name="events">Optional synchronous Core event bus for published orders.</param>
    public MavlaSquadStateMachine(
        int unitCount = 4,
        LightRegistry? lights = null,
        AcousticBus? acoustics = null,
        AttackTokenCoordinator? attackTokens = null,
        MavlaOrderBus? orders = null,
        GuardPerceptionSystem? perception = null,
        ICoreEventBus? events = null
    )
    {
        if (unitCount < 1 || unitCount > 64)
        {
            throw new ArgumentOutOfRangeException(nameof(unitCount));
        }

        _anchors = new MavlaFormationAnchor[unitCount];
        _exposure = new float[unitCount];
        _lights = lights;
        _acoustics = acoustics;
        _attackTokens = attackTokens;
        _perception = perception;
        _events = events;
        _perceptionInputs = perception is null ? null : new GuardPerceptionInput[perception.Count];
        _orders = orders ?? new MavlaOrderBus();
        MavlaFormationPlanner.Plan(
            _command,
            _anchor,
            _direction,
            _targetZone,
            unitCount,
            _anchors
        );
    }

    /// <summary>Gets the active tactical command.</summary>
    public MavlaCommand Command => _command;

    /// <summary>Gets the current deterministic phase.</summary>
    public MavlaSquadPhase Phase => _phase;

    /// <summary>Gets the current formation anchor.</summary>
    public Vector3 Anchor => _anchor;

    /// <summary>Gets the current facing or movement direction.</summary>
    public Vector3 Direction => _direction;

    /// <summary>Gets the current focused target zone.</summary>
    public Vector3 TargetZone => _targetZone;

    /// <summary>Gets the monotonically increasing order revision.</summary>
    public ulong Revision => _revision;

    /// <summary>Gets the number of coordinated salvos fired.</summary>
    public int SalvoCount => _salvoCount;

    /// <summary>Gets seconds remaining before the next salvo.</summary>
    public float VolleyRemainingSeconds => _volleyRemaining;

    /// <summary>Gets whether the current order holds fire.</summary>
    public bool HoldFire => _command == MavlaCommand.ShadowStealth || _compromised;

    /// <summary>Gets whether exposure, sound, or perception has compromised stealth.</summary>
    public bool IsCompromised => _compromised;

    /// <summary>Gets the tactical order bus owned by this state machine.</summary>
    public MavlaOrderBus Orders => _orders;

    /// <summary>Gets reusable formation anchors in squad-member order.</summary>
    public ReadOnlySpan<MavlaFormationAnchor> Anchors => _anchors;

    /// <summary>Gets a value-type snapshot without allocating.</summary>
    public MavlaSquadSnapshot Snapshot => new(
        _command,
        _phase,
        _anchor,
        _targetZone,
        _revision,
        _salvoCount,
        _volleyRemaining,
        HoldFire
    );

    /// <summary>Issues a new tactical order and recomputes formation anchors.</summary>
    /// <param name="command">Requested tactical command.</param>
    /// <param name="anchor">Formation centre in world metres.</param>
    /// <param name="direction">Non-zero facing or movement direction.</param>
    /// <param name="targetZone">Focused target-zone centre in world metres.</param>
    public void IssueOrder(
        MavlaCommand command,
        Vector3 anchor,
        Vector3 direction,
        Vector3 targetZone
    )
    {
        if (!Enum.IsDefined(command))
        {
            throw new ArgumentOutOfRangeException(nameof(command));
        }

        ValidateVector(anchor, nameof(anchor));
        ValidateVector(direction, nameof(direction));
        ValidateVector(targetZone, nameof(targetZone));
        if (direction.LengthSquared() <= 0.000001f)
        {
            throw new ArgumentException("Order direction must be non-zero.", nameof(direction));
        }

        _command = command;
        _anchor = anchor;
        _direction = Vector3.Normalize(direction);
        _targetZone = targetZone;
        _revision++;
        _salvoCount = 0;
        _volleyRemaining = command == MavlaCommand.Volley ? 0.0f : VolleyIntervalSeconds;
        _phase = command switch
        {
            MavlaCommand.HoldChokepoint => MavlaSquadPhase.Holding,
            MavlaCommand.FlankAmbush => MavlaSquadPhase.Flanking,
            MavlaCommand.Volley => MavlaSquadPhase.VolleyWindup,
            MavlaCommand.ShadowStealth => MavlaSquadPhase.Shadowing,
            _ => throw new ArgumentOutOfRangeException(nameof(command)),
        };
        _phaseRemaining = command == MavlaCommand.Volley ? 0.25f : 0.0f;
        _compromised = false;

        MavlaFormationPlanner.Plan(
            _command,
            _anchor,
            _direction,
            _targetZone,
            _anchors.Length,
            _anchors
        );
        MavlaSquadOrder order = new(_command, _anchor, _direction, _targetZone, _revision);
        _orders.Publish(order);
        _events?.Publish(order);
    }

    /// <summary>Rewrites formation anchors using the active order.</summary>
    /// <param name="destination">Caller-owned anchor storage.</param>
    public void PlanFormation(Span<MavlaFormationAnchor> destination) =>
        MavlaFormationPlanner.Plan(
            _command,
            _anchor,
            _direction,
            _targetZone,
            _anchors.Length,
            destination
        );

    /// <summary>Advances squad rules using caller-owned unit frame data.</summary>
    /// <param name="deltaSeconds">Non-negative fixed simulation step.</param>
    /// <param name="frames">One frame per squad member, in stable index order.</param>
    public void Tick(float deltaSeconds, ReadOnlySpan<MavlaUnitFrame> frames)
    {
        ValidateDelta(deltaSeconds);
        if (frames.Length != _anchors.Length)
        {
            throw new ArgumentException("One unit frame is required per squad member.", nameof(frames));
        }

        bool exposed = false;
        for (int index = 0; index < frames.Length; index++)
        {
            MavlaUnitFrame frame = frames[index];
            float exposure = _lights?.CalculateExposure(frame.Position, frame.Normal) ?? 0.0f;
            _exposure[index] = exposure;
            if (!frame.IsCovered && exposure >= StealthExposureThreshold)
            {
                exposed = true;
            }
        }

        bool loudCue = false;
        if (_command == MavlaCommand.ShadowStealth && _acoustics is not null)
        {
            int count = _acoustics.Query(_anchor, 18.0f, _acousticEvents);
            for (int index = 0; index < count; index++)
            {
                AcousticEvent eventData = _acousticEvents[index];
                if (eventData.Loudness >= AcousticHoldFireThreshold
                    && eventData.Kind is AcousticEventKind.SwordClash
                        or AcousticEventKind.ToradarGunshot
                        or AcousticEventKind.Armor
                        or AcousticEventKind.TutariHorn)
                {
                    loudCue = true;
                }
            }
        }

        _compromised = _command == MavlaCommand.ShadowStealth && (exposed || loudCue);
        if (_command == MavlaCommand.Volley)
        {
            TickVolley(deltaSeconds);
        }
        else
        {
            _phaseRemaining = 0.0f;
        }
    }

    /// <summary>Updates the optional Wave 3 perception group without per-frame allocation.</summary>
    /// <param name="inputs">One perception input per guard, in guard order.</param>
    /// <param name="occlusion">Optional shared sight occlusion query.</param>
    public void UpdatePerception(
        ReadOnlySpan<GuardPerceptionInput> inputs,
        ILightOcclusionQuery? occlusion = null
    )
    {
        if (_perception is null || _perceptionInputs is null)
        {
            throw new InvalidOperationException("This squad has no guard perception group.");
        }

        if (inputs.Length != _perception.Count)
        {
            throw new ArgumentException("One perception input is required per guard.", nameof(inputs));
        }

        inputs.CopyTo(_perceptionInputs);
        _perception.Update(_perceptionInputs, occlusion);
        for (int index = 0; index < _perception.Count; index++)
        {
            if (_perception[index].State == GuardPerceptionState.Alerted)
            {
                _compromised = true;
                return;
            }
        }
    }

    /// <summary>Gets the latest analytical exposure for one squad member.</summary>
    /// <param name="unitIndex">Zero-based squad member index.</param>
    /// <returns>Exposure in the range zero through one.</returns>
    public float GetExposure(int unitIndex)
    {
        ValidateIndex(unitIndex);
        return _exposure[unitIndex];
    }

    /// <summary>Acquires a shared Wave 2 attack token for a stable squad-unit identifier.</summary>
    /// <param name="unitId">Stable engine-independent unit identifier.</param>
    /// <returns>True when the shared coordinator grants the token.</returns>
    public bool TryAcquireAttackToken(ulong unitId) =>
        _attackTokens?.TryAcquire(unitId) ?? false;

    /// <summary>Releases a shared Wave 2 attack token for a stable squad-unit identifier.</summary>
    /// <param name="unitId">Stable engine-independent unit identifier.</param>
    public void ReleaseAttackToken(ulong unitId) => _attackTokens?.Release(unitId);

    /// <summary>Resets the squad to its initial Hold Chokepoint state.</summary>
    public void Reset()
    {
        _command = MavlaCommand.HoldChokepoint;
        _phase = MavlaSquadPhase.Holding;
        _anchor = Vector3.Zero;
        _direction = -Vector3.UnitZ;
        _targetZone = -Vector3.UnitZ * 12.0f;
        _revision = 0;
        _salvoCount = 0;
        _volleyRemaining = VolleyIntervalSeconds;
        _phaseRemaining = 0.0f;
        _compromised = false;
        Array.Clear(_exposure);
        _orders.Clear();
        if (_perception is not null)
        {
            for (int index = 0; index < _perception.Count; index++)
            {
                _perception[index].Reset();
            }
        }

        MavlaFormationPlanner.Plan(
            _command,
            _anchor,
            _direction,
            _targetZone,
            _anchors.Length,
            _anchors
        );
    }

    private void TickVolley(float deltaSeconds)
    {
        if (_phase == MavlaSquadPhase.VolleyRecovery)
        {
            _phaseRemaining = MathF.Max(0.0f, _phaseRemaining - deltaSeconds);
            if (_phaseRemaining <= 0.0f)
            {
                _phase = MavlaSquadPhase.VolleyWindup;
            }
        }

        _volleyRemaining -= deltaSeconds;
        if (_volleyRemaining > 0.0f)
        {
            return;
        }

        int due = 1 + (int)MathF.Floor(-_volleyRemaining / VolleyIntervalSeconds);
        due = Math.Min(due, 64);
        _salvoCount += due;
        _volleyRemaining += due * VolleyIntervalSeconds;
        if (_volleyRemaining <= 0.0f)
        {
            _volleyRemaining = VolleyIntervalSeconds;
        }

        _phase = MavlaSquadPhase.VolleyRecovery;
        _phaseRemaining = 0.20f;
        if (_acoustics is not null)
        {
            for (int index = 0; index < due; index++)
            {
                int sourceId = 1000 + _salvoCount - due + index;
                _acoustics.Publish(AcousticEvent.ToradarGunshot(sourceId, _targetZone));
            }
        }
    }

    private void ValidateIndex(int unitIndex)
    {
        if (unitIndex < 0 || unitIndex >= _anchors.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(unitIndex));
        }
    }

    private static void ValidateDelta(float deltaSeconds)
    {
        if (!float.IsFinite(deltaSeconds) || deltaSeconds < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
        }
    }

    private static void ValidateVector(Vector3 value, string name)
    {
        if (!float.IsFinite(value.X) || !float.IsFinite(value.Y) || !float.IsFinite(value.Z))
        {
            throw new ArgumentOutOfRangeException(name);
        }
    }
}
