namespace BladesOfTheDeccan.Core.Camera;

using System;
using System.Numerics;

/// <summary>Pure C# input for the third-person combat camera.</summary>
/// <param name="LookDelta">Mouse or right-stick look delta.</param>
/// <param name="FocusPosition">Player focus point in world space.</param>
/// <param name="TargetPosition">Current lock-on target position.</param>
/// <param name="HasTarget">Whether a valid lock-on target exists.</param>
/// <param name="ToggleLockOn">Whether lock-on was toggled this frame.</param>
/// <param name="DeltaSeconds">Elapsed frame time.</param>
/// <param name="Sensitivity">Radians per look-delta unit.</param>
public readonly record struct CombatCameraInput(
    Vector2 LookDelta,
    Vector3 FocusPosition,
    Vector3 TargetPosition,
    bool HasTarget,
    bool ToggleLockOn,
    float DeltaSeconds,
    float Sensitivity
);

/// <summary>Engine-independent camera transform values.</summary>
/// <param name="Position">World-space camera position.</param>
/// <param name="Forward">Normalized look direction.</param>
/// <param name="Up">Normalized up direction.</param>
public readonly record struct CombatCameraPose(
    Vector3 Position,
    Vector3 Forward,
    Vector3 Up
);

/// <summary>
/// Deterministic third-person orbit and lock-on camera math.
/// It has no Godot dependency; a Godot adapter applies the resulting pose.
/// </summary>
public sealed class CombatCameraRig
{
    private const float MinPitch = -0.20f;
    private const float MaxPitch = 1.15f;
    private readonly float _distance;
    private readonly float _height;
    private float _yaw;
    private float _pitch = 0.25f;
    private float _distanceScale = 1.0f;
    private bool _lockedOn;
    private bool _hasTarget;
    private Vector3 _focus = Vector3.Zero;
    private Vector3 _target = Vector3.Zero;

    /// <summary>Creates a camera rig.</summary>
    /// <param name="distance">Default orbit distance in meters.</param>
    /// <param name="height">Focus height above the player's feet in meters.</param>
    public CombatCameraRig(float distance = 4.5f, float height = 1.25f)
    {
        if (float.IsNaN(distance) || float.IsInfinity(distance) || distance <= 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(distance));
        }

        if (float.IsNaN(height) || float.IsInfinity(height) || height < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(height));
        }

        _distance = distance;
        _height = height;
        CurrentPose = CalculatePose();
    }

    /// <summary>Gets whether lock-on is active.</summary>
    public bool IsLockedOn => _lockedOn;

    /// <summary>Gets the current yaw in radians.</summary>
    public float YawRadians => _yaw;

    /// <summary>Gets the current pitch in radians.</summary>
    public float PitchRadians => _pitch;

    /// <summary>Gets the latest computed pose.</summary>
    public CombatCameraPose CurrentPose { get; private set; }

    /// <summary>Changes orbit distance while preserving a safe minimum.</summary>
    /// <param name="scale">Collision-adjusted distance multiplier.</param>
    public void SetDistanceScale(float scale)
    {
        if (float.IsNaN(scale) || float.IsInfinity(scale))
        {
            throw new ArgumentOutOfRangeException(nameof(scale));
        }

        _distanceScale = Math.Clamp(scale, 0.20f, 1.0f);
    }

    /// <summary>Updates orbit, lock-on, smoothing, and the camera pose.</summary>
    /// <param name="input">Pure C# camera input.</param>
    /// <returns>The updated pose.</returns>
    public CombatCameraPose Update(CombatCameraInput input)
    {
        if (float.IsNaN(input.DeltaSeconds) || float.IsInfinity(input.DeltaSeconds) || input.DeltaSeconds < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(input.DeltaSeconds));
        }

        if (float.IsNaN(input.Sensitivity) || float.IsInfinity(input.Sensitivity) || input.Sensitivity < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(input.Sensitivity));
        }

        _focus = input.FocusPosition + new Vector3(0.0f, _height, 0.0f);
        _target = input.TargetPosition;
        _hasTarget = input.HasTarget;
        if (!_hasTarget)
        {
            _lockedOn = false;
        }
        else if (input.ToggleLockOn)
        {
            _lockedOn = !_lockedOn;
        }

        if (!_lockedOn)
        {
            _yaw -= input.LookDelta.X * input.Sensitivity;
            _pitch = Math.Clamp(
                _pitch + (input.LookDelta.Y * input.Sensitivity),
                MinPitch,
                MaxPitch
            );
        }
        else
        {
            Vector3 toTarget = _target - _focus;
            if (toTarget.LengthSquared() > 0.0001f)
            {
                Vector3 direction = Vector3.Normalize(toTarget);
                float desiredYaw = MathF.Atan2(direction.X, direction.Z);
                float desiredPitch = Math.Clamp(-MathF.Asin(direction.Y), MinPitch, MaxPitch);
                float blend = 1.0f - MathF.Exp(-12.0f * input.DeltaSeconds);
                _yaw = LerpAngle(_yaw, desiredYaw, blend);
                _pitch = MathF.Lerp(_pitch, desiredPitch, blend);
            }
        }

        CurrentPose = CalculatePose();
        return CurrentPose;
    }

    private CombatCameraPose CalculatePose()
    {
        float cosPitch = MathF.Cos(_pitch);
        Vector3 orbitForward = Vector3.Normalize(new Vector3(
            MathF.Sin(_yaw) * cosPitch,
            -MathF.Sin(_pitch),
            MathF.Cos(_yaw) * cosPitch
        ));
        Vector3 position = _focus - (orbitForward * (_distance * _distanceScale));
        Vector3 forward = orbitForward;
        if (_lockedOn && _hasTarget)
        {
            Vector3 toTarget = _target - position;
            if (toTarget.LengthSquared() > 0.0001f)
            {
                forward = Vector3.Normalize(toTarget);
            }
        }

        return new CombatCameraPose(position, forward, Vector3.UnitY);
    }

    private static float LerpAngle(float from, float to, float amount)
    {
        float difference = MathF.IEEERemainder(to - from, MathF.Tau);
        return from + (difference * amount);
    }
}
