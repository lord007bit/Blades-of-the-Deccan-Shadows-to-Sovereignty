namespace BladesOfTheDeccan.Core.Stealth;

using System.Numerics;

/// <summary>Deterministic behind-target and perception eligibility for Wagh Nakh takedowns.</summary>
public sealed class WaghNakhSystem
{
    /// <summary>Evaluates takedown eligibility without changing guard state.</summary>
    /// <param name="targetId">Stable target identifier.</param>
    /// <param name="attackerPosition">Attacker position in world metres.</param>
    /// <param name="targetPosition">Target position in world metres.</param>
    /// <param name="targetForward">Target viewing direction.</param>
    /// <param name="targetState">Current guard perception state.</param>
    /// <param name="maxDistance">Maximum takedown reach in metres.</param>
    public WaghNakhEligibility Evaluate(
        int targetId,
        Vector3 attackerPosition,
        Vector3 targetPosition,
        Vector3 targetForward,
        GuardPerceptionState targetState,
        float maxDistance = 1.6f
    )
    {
        _ = targetId;
        if (!IsFinite(attackerPosition) || !IsFinite(targetPosition) || !IsFinite(targetForward)
            || targetForward.LengthSquared() <= 0.000001f || !float.IsFinite(maxDistance) || maxDistance <= 0.0f
            || targetState is not GuardPerceptionState.Unaware and not GuardPerceptionState.Suspicious
            and not GuardPerceptionState.Alerted)
        {
            return new WaghNakhEligibility(false, WaghNakhFailureReason.InvalidGeometry);
        }

        Vector3 toAttacker = attackerPosition - targetPosition;
        if (toAttacker.Length() > maxDistance)
        {
            return new WaghNakhEligibility(false, WaghNakhFailureReason.TooFar);
        }

        if (targetState == GuardPerceptionState.Alerted)
        {
            return new WaghNakhEligibility(false, WaghNakhFailureReason.AlertedTarget);
        }

        Vector3 forward = Vector3.Normalize(targetForward);
        if (Vector3.Dot(forward, toAttacker) >= 0.0f)
        {
            return new WaghNakhEligibility(false, WaghNakhFailureReason.TargetFacing);
        }

        return new WaghNakhEligibility(true, WaghNakhFailureReason.None);
    }

    /// <summary>Resolves an eligible takedown into a value-type gameplay result.</summary>
    /// <param name="targetId">Stable target identifier.</param>
    /// <param name="attackerPosition">Attacker position in world metres.</param>
    /// <param name="targetPosition">Target position in world metres.</param>
    /// <param name="targetForward">Target viewing direction.</param>
    /// <param name="targetState">Current guard perception state.</param>
    /// <param name="maxDistance">Maximum takedown reach in metres.</param>
    public WaghNakhResolution TryResolve(
        int targetId,
        Vector3 attackerPosition,
        Vector3 targetPosition,
        Vector3 targetForward,
        GuardPerceptionState targetState,
        float maxDistance = 1.6f
    )
    {
        WaghNakhEligibility eligibility = Evaluate(
            targetId,
            attackerPosition,
            targetPosition,
            targetForward,
            targetState,
            maxDistance
        );
        return eligibility.IsEligible
            ? new WaghNakhResolution(true, targetId, WaghNakhFailureReason.None)
            : new WaghNakhResolution(false, targetId, eligibility.Reason);
    }

    private static bool IsFinite(Vector3 value) =>
        float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z);
}
