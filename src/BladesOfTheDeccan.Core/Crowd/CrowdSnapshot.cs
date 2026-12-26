namespace BladesOfTheDeccan.Core.Crowd;

using System.Runtime.InteropServices;

/// <summary>Per-frame crowd state, exposed as a value-type snapshot.</summary>
/// <param name="TierACount">Current full-AI fighter count.</param>
/// <param name="TierBCount">Current deterministic instanced fighter count.</param>
/// <param name="TierCCount">Current active far-vista fighter count.</param>
/// <param name="ReserveCount">Number of inactive pooled reserve slots.</param>
/// <param name="TierAPromotions">Promotions into Tier A in the current update.</param>
/// <param name="TierADemotions">Demotions from Tier A in the current update.</param>
/// <param name="TickCount">Monotonically increasing crowd tick count.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct CrowdSnapshot(
    int TierACount,
    int TierBCount,
    int TierCCount,
    int ReserveCount,
    int TierAPromotions,
    int TierADemotions,
    ulong TickCount
);
