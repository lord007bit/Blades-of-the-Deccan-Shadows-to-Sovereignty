namespace BladesOfTheDeccan.Core.Stealth;

using System;
using System.Numerics;

/// <summary>Deterministic behind-target and perception eligibility for Wagh Nakh takedowns.</summary>
public sealed class WaghNakhSystem
{
    private readonly float _defaultMaxDistance;

    /// <summary>Creates a takedown system with a default interaction reach.</summary>
    /// <param name="defaultMaxDistance">Default takedown reach in metres.</param>
    public WaghNakhSystem(float defaultMaxDistance = 1.6f)
    {
        if (!float.IsFinite(defaultMaxDistance))
        {
            throw new ArgumentOutOfRangeException(nameof(defaultMaxDistance));
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(defaultMaxDistance, nameof(defaultMaxDistance));
        _defaultMaxDistance = defaultMaxDistance;
    }

    /// <summary>Evaluates takedown eligibility without changing guard state.</summary>
    /// <param name="targetId">Stable target identifier.</param>
    /// <param name="attackerPosition">Attacker position in world metres.</param>
    /// <param name="targetPosition">Target position in world metres.</param>
    /// <param name="targetForward">Target viewing direction.</param>
    /// <param name="targetState">Current guard perception state.</param>
    /// <param name="maxDistance">Optional reach override in metres; defaults to the system reach.</param>
    /// <param name="ledgeVantage">Whether the attacker has a valid elevated ledge vantage.</param>
    public WaghNakhEligibility Evaluate(
        int targetId,
        Vector3 attackerPosition,
        Vector3 targetPosition,
        Vector3 targetForward,
        GuardPerceptionState targetState,
        float? maxDistance = null,
        bool ledgeVantage = false
    )
    {
        float reach = maxDistance ?? _defaultMaxDistance;
        _ = targetId;
        if (!IsFinite(attackerPosition) || !IsFinite(targetPosition) || !IsFinite(targetForward)
            || targetForward.LengthSquared() <= 0.000001f || !float.IsFinite(reach) || reach <= 0.0f
            || targetState is not GuardPerceptionState.Unaware and not GuardPerceptionState.Suspicious
            and not GuardPerceptionState.Alerted)
        {
            return new WaghNakhEligibility(false, WaghNakhFailureReason.InvalidGeometry);
        }

        Vector3 toAttacker = attackerPosition - targetPosition;
        if (toAttacker.Length() > reach)
        {
            return new WaghNakhEligibility(false, WaghNakhFailureReason.TooFar);
        }

        if (targetState == GuardPerceptionState.Alerted)
        {
            return new WaghNakhEligibility(false, WaghNakhFailureReason.AlertedTarget);
        }

        if (ledgeVantage)
        {
            if (attackerPosition.Y <= targetPosition.Y + 0.75f)
            {
                return new WaghNakhEligibility(false, WaghNakhFailureReason.InvalidGeometry);
            }
        }
        else
        {
            Vector3 forward = Vector3.Normalize(targetForward);
            if (Vector3.Dot(forward, toAttacker) >= 0.0f)
            {
                return new WaghNakhEligibility(false, WaghNakhFailureReason.TargetFacing);
            }
        }

        return new WaghNakhEligibility(true, WaghNakhFailureReason.None);
    }

    /// <summary>Resolves an eligible takedown into a value-type gameplay result.</summary>
    /// <param name="targetId">Stable target identifier.</param>
    /// <param name="attackerPosition">Attacker position in world metres.</param>
    /// <param name="targetPosition">Target position in world metres.</param>
    /// <param name="targetForward">Target viewing direction.</param>
    /// <param name="targetState">Current guard perception state.</param>
    /// <param name="maxDistance">Optional reach override in metres; defaults to the system reach.</param>
    /// <param name="ledgeVantage">Whether the attacker has a valid elevated ledge vantage.</param>
    public WaghNakhResolution TryResolve(
        int targetId,
        Vector3 attackerPosition,
        Vector3 targetPosition,
        Vector3 targetForward,
        GuardPerceptionState targetState,
        float? maxDistance = null,
        bool ledgeVantage = false
    )
    {
        float reach = maxDistance ?? _defaultMaxDistance;
        WaghNakhEligibility eligibility = Evaluate(
            targetId,
            attackerPosition,
            targetPosition,
            targetForward,
            targetState,
            reach,
            ledgeVantage
        );
        return eligibility.IsEligible
            ? new WaghNakhResolution(true, targetId, WaghNakhFailureReason.None)
            : new WaghNakhResolution(false, targetId, eligibility.Reason);
    }

    private static bool IsFinite(Vector3 value) =>
        float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z);
}
