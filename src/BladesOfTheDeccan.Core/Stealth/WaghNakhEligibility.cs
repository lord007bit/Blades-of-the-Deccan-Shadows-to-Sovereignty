namespace BladesOfTheDeccan.Core.Stealth;

using System.Runtime.InteropServices;

/// <summary>Value-type Wagh Nakh eligibility result.</summary>
/// <param name="IsEligible">Whether the takedown can be resolved.</param>
/// <param name="Reason">Failure reason, or None when eligible.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct WaghNakhEligibility(bool IsEligible, WaghNakhFailureReason Reason);
