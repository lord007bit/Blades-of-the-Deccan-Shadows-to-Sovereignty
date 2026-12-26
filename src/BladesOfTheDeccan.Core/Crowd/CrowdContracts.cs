namespace BladesOfTheDeccan.Core.Crowd;

using System.Numerics;
using System.Runtime.InteropServices;

/// <summary>Fixed-size tactical crowd configuration.</summary>
/// <param name="TierACapacity">Maximum full-AI inner-tier capacity; must not exceed twenty.</param>
/// <param name="TierBCapacity">Mid-range instanced capacity; must hold at least 100 fighters.</param>
/// <param name="TierCCapacity">Maximum active far-vista fighter count.</param>
/// <param name="InitialTierACount">Number of full-AI fighters allocated at construction.</param>
/// <param name="InitialTierBCount">Number of deterministic instanced fighters allocated at construction.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct CrowdConfiguration(
    int TierACapacity,
    int TierBCapacity,
    int TierCCapacity,
    int InitialTierACount,
    int InitialTierBCount
)
{
    /// <summary>Returns the standard 20 full-AI, 120 instanced, and 40 reserve configuration.</summary>
    public static CrowdConfiguration Default() => new(20, 120, 40, 20, 120);
}

/// <summary>Immutable fighter state used by concentric deterministic crowd simulation.</summary>
/// <param name="Id">Stable pooled fighter identifier.</param>
/// <param name="Tier">Current concentric simulation tier.</param>
/// <param name="Position">World-space position in metres.</param>
/// <param name="Velocity">World-space velocity in metres per second.</param>
/// <param name="Heading">Normalized facing direction.</param>
/// <param name="Lane">Deterministic battle-lane index.</param>
/// <param name="ClipPhase">Current animation phase.</param>
/// <param name="ClipFrame">Frame in the current VAT clip, from zero upward.</param>
/// <param name="Tint">Saffron/team tint as a linear RGBA value.</param>
/// <param name="IsActive">Whether this pooled slot currently represents an active fighter.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct CrowdFighter(
    int Id,
    BattlefieldTier Tier,
    Vector3 Position,
    Vector3 Velocity,
    Vector3 Heading,
    int Lane,
    CrowdClipPhase ClipPhase,
    int ClipFrame,
    Vector4 Tint,
    bool IsActive
);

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

/// <summary>Visual contract for a crowd banner, expressed without Godot resource types.</summary>
/// <param name="FighterId">Owner fighter identifier.</param>
/// <param name="Position">Banner-base position in world metres.</param>
/// <param name="WindStrength">Normalized wind strength from zero through one.</param>
/// <param name="SaffronTint">Linear saffron Bhagwa cloth tint.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct CrowdBannerVisual(
    int FighterId,
    Vector3 Position,
    float WindStrength,
    Vector4 SaffronTint
);

/// <summary>Visual contract for a coordinated volley arrow.</summary>
/// <param name="Id">Stable visual identifier.</param>
/// <param name="Source">Arrow origin in world metres.</param>
/// <param name="Destination">Arrow target in world metres.</param>
/// <param name="Progress">Normalized flight progress from zero through one.</param>
/// <param name="Active">Whether the pooled visual is currently firing.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct CrowdArrowVisual(
    int Id,
    Vector3 Source,
    Vector3 Destination,
    float Progress,
    bool Active
);
