namespace BladesOfTheDeccan.Core.Stealth;

using System;
using System.Numerics;

/// <summary>Deterministic sight-cone and exposure-driven guard perception.</summary>
public sealed class GuardPerceptionAgent
{
    private readonly int _id;
    private readonly float _sightRange;
    private readonly float _coneCosine;
    private readonly float _suspicionThreshold;
    private readonly float _alertThreshold;
    private readonly float _investigationSeconds;
    private Vector3 _position;
    private Vector3 _forward;
    private GuardPerceptionState _state = GuardPerceptionState.Unaware;
    private float _exposure;
    private Vector3 _lastKnownPosition;
    private float _investigationRemaining;

    /// <summary>Creates a guard with immutable sight and timing tuning.</summary>
    /// <param name="id">Stable guard identifier.</param>
    /// <param name="position">Initial guard position in world metres.</param>
    /// <param name="forward">Initial normalized viewing direction.</param>
    /// <param name="sightRange">Maximum sight distance in metres.</param>
    /// <param name="coneDegrees">Full sight-cone angle in degrees.</param>
    /// <param name="suspicionThreshold">Exposure required for Suspicious.</param>
    /// <param name="alertThreshold">Exposure required for Alerted.</param>
    /// <param name="investigationSeconds">Time spent investigating a last-known position.</param>
    public GuardPerceptionAgent(
        int id,
        Vector3 position,
        Vector3 forward,
        float sightRange = 18.0f,
        float coneDegrees = 70.0f,
        float suspicionThreshold = 0.35f,
        float alertThreshold = 0.80f,
        float investigationSeconds = 4.0f
    )
    {
        ValidateVector(position, nameof(position));
        ValidateVector(forward, nameof(forward));
        ValidatePositive(sightRange, nameof(sightRange));
        if (!float.IsFinite(coneDegrees) || coneDegrees <= 0.0f || coneDegrees > 180.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(coneDegrees));
        }

        ValidatePositive(suspicionThreshold, nameof(suspicionThreshold));
        ValidatePositive(alertThreshold, nameof(alertThreshold));
        if (suspicionThreshold >= alertThreshold || alertThreshold > 1.0f)
        {
            throw new ArgumentException(
                "Thresholds must satisfy 0 < suspicious < alert <= 1.",
                nameof(suspicionThreshold)
            );
        }

        ValidatePositive(investigationSeconds, nameof(investigationSeconds));
        if (forward.LengthSquared() <= 0.000001f)
        {
            throw new ArgumentException("Guard forward must be non-zero.", nameof(forward));
        }

        _id = id;
        _position = position;
        _forward = Vector3.Normalize(forward);
        _sightRange = sightRange;
        _coneCosine = MathF.Cos(coneDegrees * MathF.PI / 360.0f);
        _suspicionThreshold = suspicionThreshold;
        _alertThreshold = alertThreshold;
        _investigationSeconds = investigationSeconds;
        _lastKnownPosition = position;
    }

    /// <summary>Gets the stable guard identifier.</summary>
    public int Id => _id;

    /// <summary>Gets the current guard position.</summary>
    public Vector3 Position => _position;

    /// <summary>Gets the current normalized viewing direction.</summary>
    public Vector3 Forward => _forward;

    /// <summary>Gets the current perception state.</summary>
    public GuardPerceptionState State => _state;

    /// <summary>Gets the current accumulated exposure.</summary>
    public float Exposure => _exposure;

    /// <summary>Gets the last known target or alarm position.</summary>
    public Vector3 LastKnownPosition => _lastKnownPosition;

    /// <summary>Gets the remaining investigation time.</summary>
    public float InvestigationRemaining => _investigationRemaining;

    /// <summary>Gets a value-type snapshot without allocating.</summary>
    public GuardPerceptionSnapshot Snapshot => new(
        _state,
        _exposure,
        _lastKnownPosition,
        _investigationRemaining,
        _state != GuardPerceptionState.Unaware && _investigationRemaining > 0.0f
    );

    /// <summary>Updates guard pose without changing perception state.</summary>
    /// <param name="position">New guard position in world metres.</param>
    /// <param name="forward">New non-zero viewing direction.</param>
    public void SetPose(Vector3 position, Vector3 forward)
    {
        ValidateVector(position, nameof(position));
        ValidateVector(forward, nameof(forward));
        if (forward.LengthSquared() <= 0.000001f)
        {
            throw new ArgumentException("Guard forward must be non-zero.", nameof(forward));
        }

        _position = position;
        _forward = Vector3.Normalize(forward);
    }

    /// <summary>Accumulates sight exposure and advances the three-stage state machine.</summary>
    /// <param name="input">Current target and frame data.</param>
    /// <param name="occlusion">Optional sight occlusion query.</param>
    /// <returns>The resulting state.</returns>
    public GuardPerceptionState Update(
        GuardPerceptionInput input,
        ILightOcclusionQuery? occlusion = null
    )
    {
        ValidateInput(input);
        bool visible = CanSee(input, occlusion);
        if (visible)
        {
            _lastKnownPosition = input.TargetPosition;
            _investigationRemaining = _investigationSeconds;
            if (_state != GuardPerceptionState.Alerted)
            {
                _exposure = MathF.Min(
                    1.0f,
                    _exposure + (Math.Clamp(input.TargetExposure, 0.0f, 1.0f) * input.DeltaSeconds)
                );
                if (_exposure >= _alertThreshold)
                {
                    _state = GuardPerceptionState.Alerted;
                }
                else if (_exposure >= _suspicionThreshold)
                {
                    _state = GuardPerceptionState.Suspicious;
                }
                else
                {
                    _state = GuardPerceptionState.Unaware;
                }
            }

            return _state;
        }

        if (_state == GuardPerceptionState.Alerted)
        {
            _investigationRemaining = MathF.Max(0.0f, _investigationRemaining - input.DeltaSeconds);
            if (_investigationRemaining <= 0.0f)
            {
                _state = GuardPerceptionState.Suspicious;
                _exposure = _suspicionThreshold;
                _investigationRemaining = _investigationSeconds;
            }

            return _state;
        }

        if (_state == GuardPerceptionState.Suspicious)
        {
            _investigationRemaining = MathF.Max(0.0f, _investigationRemaining - input.DeltaSeconds);
            if (_investigationRemaining <= 0.0f)
            {
                _state = GuardPerceptionState.Unaware;
                _exposure = 0.0f;
            }

            return _state;
        }

        _exposure = MathF.Max(0.0f, _exposure - (input.DeltaSeconds * 0.25f));
        return _state;
    }

    /// <summary>Raises this guard's local alarm at a known position.</summary>
    /// <param name="origin">Alarm origin in world metres.</param>
    public void Alert(Vector3 origin)
    {
        ValidateVector(origin, nameof(origin));
        _state = GuardPerceptionState.Alerted;
        _exposure = _alertThreshold;
        _lastKnownPosition = origin;
        _investigationRemaining = _investigationSeconds;
    }

    /// <summary>Marks an acoustic or torch cue as suspicious without raising a full alarm.</summary>
    /// <param name="origin">Investigated position in world metres.</param>
    public void Investigate(Vector3 origin)
    {
        ValidateVector(origin, nameof(origin));
        if (_state == GuardPerceptionState.Alerted)
        {
            return;
        }

        _state = GuardPerceptionState.Suspicious;
        _exposure = MathF.Max(_exposure, _suspicionThreshold);
        _lastKnownPosition = origin;
        _investigationRemaining = _investigationSeconds;
    }

    /// <summary>Resets perception to Unaware while retaining sight tuning.</summary>
    public void Reset()
    {
        _state = GuardPerceptionState.Unaware;
        _exposure = 0.0f;
        _lastKnownPosition = _position;
        _investigationRemaining = 0.0f;
    }

    private bool CanSee(GuardPerceptionInput input, ILightOcclusionQuery? occlusion)
    {
        if (!input.HasTarget)
        {
            return false;
        }

        Vector3 toTarget = input.TargetPosition - _position;
        float distanceSquared = toTarget.LengthSquared();
        if (distanceSquared > _sightRange * _sightRange)
        {
            return false;
        }

        float distance = MathF.Sqrt(distanceSquared);
        if (distance <= 0.0001f)
        {
            return true;
        }

        if (Vector3.Dot(_forward, toTarget / distance) < _coneCosine)
        {
            return false;
        }

        return occlusion is null || !occlusion.IsOccluded(_position, input.TargetPosition);
    }

    private static void ValidateInput(GuardPerceptionInput input)
    {
        ValidateVector(input.TargetPosition, nameof(input));
        if (!float.IsFinite(input.TargetExposure) || input.TargetExposure < 0.0f
            || !float.IsFinite(input.DeltaSeconds) || input.DeltaSeconds < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(input));
        }
    }

    private static void ValidateVector(Vector3 value, string name)
    {
        if (!float.IsFinite(value.X) || !float.IsFinite(value.Y) || !float.IsFinite(value.Z))
        {
            throw new ArgumentOutOfRangeException(name);
        }
    }

    private static void ValidatePositive(float value, string name)
    {
        if (!float.IsFinite(value) || value <= 0.0f)
        {
            throw new ArgumentOutOfRangeException(name);
        }
    }
}
