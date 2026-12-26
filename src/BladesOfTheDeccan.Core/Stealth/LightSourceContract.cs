namespace BladesOfTheDeccan.Core.Stealth;

using System.Numerics;
using System.Runtime.InteropServices;

/// <summary>Engine-independent values needed to evaluate one light source.</summary>
/// <param name="Id">Stable source identifier; directional sources use zero and one.</param>
/// <param name="Kind">Directional or omni source kind.</param>
/// <param name="Position">Torch position in world metres.</param>
/// <param name="Direction">Normalized direction from a surface toward a directional light.</param>
/// <param name="Radius">Omni light radius in metres; zero for directional lights.</param>
/// <param name="Attenuation">Positive omni falloff exponent.</param>
/// <param name="Intensity">Non-negative analytical intensity.</param>
/// <param name="CastsShadows">Whether an occlusion query should be applied.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct LightSourceContract(
    int Id,
    LightSourceKind Kind,
    Vector3 Position,
    Vector3 Direction,
    float Radius,
    float Attenuation,
    float Intensity,
    bool CastsShadows
);
