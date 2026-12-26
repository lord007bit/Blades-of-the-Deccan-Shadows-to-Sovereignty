namespace BladesOfTheDeccan.Core.Crowd;

using System.Runtime.InteropServices;

/// <summary>Fixed-size tactical crowd configuration.</summary>
/// <param name="TierACapacity">Maximum full-AI inner-tier capacity; must not exceed twenty.</param>
/// <param name="TierBCapacity">Mid-range instanced capacity; must hold at least 100 fighters.</param>
/// <param name="TierCCapacity">Maximum active far-vista fighter count.</param>
/// <param name="InitialTierACount">Number of full-AI fighters allocated at construction.</param>
/// <param name="InitialTierBCount">Number of deterministic instanced fighters allocated at construction.</param>
/// <param name="UseSiegeBands">Whether to use the Wave 4B 18/55/150 metre tier bands and hysteresis.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct CrowdConfiguration(
    int TierACapacity,
    int TierBCapacity,
    int TierCCapacity,
    int InitialTierACount,
    int InitialTierBCount,
    bool UseSiegeBands = false
)
{
    /// <summary>Returns the standard 20 full-AI, 120 instanced, and 40 reserve configuration.</summary>
    public static CrowdConfiguration Default() => new(20, 120, 40, 20, 120);
}
