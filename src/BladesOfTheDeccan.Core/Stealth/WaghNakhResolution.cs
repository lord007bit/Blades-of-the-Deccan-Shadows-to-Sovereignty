namespace BladesOfTheDeccan.Core.Stealth;

/// <summary>Value-type Wagh Nakh resolution for a gameplay adapter to apply.</summary>
/// <param name="Resolved">Whether the takedown resolved successfully.</param>
/// <param name="TargetId">Target identifier.</param>
/// <param name="Reason">Failure reason, or None after a successful resolution.</param>
public readonly record struct WaghNakhResolution(bool Resolved, int TargetId, WaghNakhFailureReason Reason);
