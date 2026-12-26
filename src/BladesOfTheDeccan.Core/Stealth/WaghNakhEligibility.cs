namespace BladesOfTheDeccan.Core.Stealth;

/// <summary>Value-type Wagh Nakh eligibility result.</summary>
/// <param name="IsEligible">Whether the takedown can be resolved.</param>
/// <param name="Reason">Failure reason, or None when eligible.</param>
public readonly record struct WaghNakhEligibility(bool IsEligible, WaghNakhFailureReason Reason);
