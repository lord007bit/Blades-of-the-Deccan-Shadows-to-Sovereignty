namespace BladesOfTheDeccan.Core.Stealth;

using System.Runtime.InteropServices;

/// <summary>Value-type Wagh Nakh resolution for a gameplay adapter to apply.</summary>
/// <param name="Resolved">Whether the takedown resolved successfully.</param>
/// <param name="TargetId">Target identifier.</param>
/// <param name="Reason">Failure reason, or None after a successful resolution.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct WaghNakhResolution(bool Resolved, int TargetId, WaghNakhFailureReason Reason);
