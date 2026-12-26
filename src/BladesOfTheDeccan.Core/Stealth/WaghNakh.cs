namespace BladesOfTheDeccan.Core.Stealth;

using System;
using System.Numerics;

/// <summary>Reason a Wagh Nakh takedown cannot be resolved.</summary>
public enum WaghNakhFailureReason
{
    /// <summary>No failure; the takedown is eligible or resolved.</summary>
    None,
    /// <summary>The attacker is outside the interaction reach.</summary>
    TooFar,
    /// <summary>An alerted target is not eligible.</summary>
    AlertedTarget,
    /// <summary>The attacker is not behind the target.</summary>
    TargetFacing,
    /// <summary>A position or direction was invalid.</summary>
    InvalidGeometry,
}

/// <summary>Value-type Wagh Nakh eligibility result.</summary>
/// <param name="IsEligible">Whether the takedown can be resolved.</param>
/// <param name="Reason">Failure reason, or None when eligible.</param>
public readonly record struct WaghNakhEligibility(bool IsEligible, WaghNakhFailureReason Reason);

/// <summary>Value-type Wagh Nakh resolution for a gameplay adapter to apply.</summary>
/// <param name="Resolved">Whether the takedown resolved successfully.</param>
/// <param name="TargetId">Target identifier.</param>
/// <param name="Reason">Failure reason, or None after a successful resolution.</param>
public readonly record struct WaghNakhResolution(bool Resolved, int TargetId, WaghNakhFailureReason Reason);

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
