namespace BladesOfTheDeccan.Core.Stealth;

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
