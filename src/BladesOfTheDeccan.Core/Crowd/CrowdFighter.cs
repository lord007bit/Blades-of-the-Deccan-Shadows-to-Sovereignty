namespace BladesOfTheDeccan.Core.Crowd;

using System.Numerics;
using System.Runtime.InteropServices;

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
