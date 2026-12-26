namespace BladesOfTheDeccan.Core.Crowd;

using System.Numerics;
using System.Runtime.InteropServices;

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
