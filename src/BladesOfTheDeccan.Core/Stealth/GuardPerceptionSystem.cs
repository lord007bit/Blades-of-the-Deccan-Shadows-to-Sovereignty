namespace BladesOfTheDeccan.Core.Stealth;

using System;
using System.Numerics;

/// <summary>Owns a fixed guard group and propagates local alarms without allocating.</summary>
public sealed class GuardPerceptionSystem
{
    private readonly GuardPerceptionAgent[] _guards;

    /// <summary>Creates a group around a fixed guard array.</summary>
    /// <param name="guards">Guard agents; the array is retained, not copied.</param>
    public GuardPerceptionSystem(GuardPerceptionAgent[] guards)
    {
        ArgumentNullException.ThrowIfNull(guards);
        if (guards.Length == 0)
        {
            throw new ArgumentException("At least one guard is required.", nameof(guards));
        }

        for (int index = 0; index < guards.Length; index++)
        {
            ArgumentNullException.ThrowIfNull(guards[index], paramName: nameof(guards));
        }

        _guards = guards;
    }

    /// <summary>Gets the number of guards.</summary>
    public int Count => _guards.Length;

    /// <summary>Gets one guard by index.</summary>
    /// <param name="index">Zero-based guard index.</param>
    public GuardPerceptionAgent this[int index] => _guards[index];

    /// <summary>Updates all guards and propagates newly raised alarms locally.</summary>
    /// <param name="inputs">One input per guard, in the same order as the guard array.</param>
    /// <param name="occlusion">Optional shared sight occlusion query.</param>
    public void Update(GuardPerceptionInput[] inputs, ILightOcclusionQuery? occlusion = null)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        if (inputs.Length != _guards.Length)
        {
            throw new ArgumentException("One perception input is required per guard.", nameof(inputs));
        }

        for (int index = 0; index < _guards.Length; index++)
        {
            GuardPerceptionAgent guard = _guards[index];
            GuardPerceptionState previous = guard.State;
            guard.Update(inputs[index], occlusion);
            if (previous != GuardPerceptionState.Alerted && guard.State == GuardPerceptionState.Alerted)
            {
                _ = PropagateLocalAlarm(index, guard.LastKnownPosition, 12.0f);
            }
        }
    }

    /// <summary>Alerts nearby guards around one source without allocating.</summary>
    /// <param name="sourceIndex">Source guard index to exclude.</param>
    /// <param name="origin">Alarm origin in world metres.</param>
    /// <param name="radius">Local propagation radius in metres.</param>
    /// <returns>Number of guards alerted by this call.</returns>
    public int PropagateLocalAlarm(int sourceIndex, Vector3 origin, float radius)
    {
        if (sourceIndex < 0 || sourceIndex >= _guards.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(sourceIndex));
        }

        if (!float.IsFinite(radius) || radius < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(radius));
        }

        int count = 0;
        float radiusSquared = radius * radius;
        for (int index = 0; index < _guards.Length; index++)
        {
            if (index == sourceIndex)
            {
                continue;
            }

            GuardPerceptionAgent guard = _guards[index];
            if ((guard.Position - origin).LengthSquared() > radiusSquared)
            {
                continue;
            }

            guard.Alert(origin);
            count++;
        }

        return count;
    }
}
