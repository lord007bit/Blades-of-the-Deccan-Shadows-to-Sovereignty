namespace BladesOfTheDeccan.Core.Stealth;

using System;
using System.Numerics;

/// <summary>Identifies an analytical light source without referencing Godot.</summary>
public enum LightSourceKind
{
    /// <summary>Directional sunlight.</summary>
    Sun,
    /// <summary>Directional moonlight.</summary>
    Moon,
    /// <summary>Point light corresponding to a Godot OmniLight3D torch.</summary>
    OmniTorch,
}

/// <summary>Engine-independent values needed to evaluate one light source.</summary>
/// <param name="Id">Stable source identifier; directional sources use zero and one.</param>
/// <param name="Kind">Directional or omni source kind.</param>
/// <param name="Position">Torch position in world metres.</param>
/// <param name="Direction">Normalized direction from a surface toward a directional light.</param>
/// <param name="Radius">Omni light radius in metres; zero for directional lights.</param>
/// <param name="Attenuation">Positive omni falloff exponent.</param>
/// <param name="Intensity">Non-negative analytical intensity.</param>
/// <param name="CastsShadows">Whether an occlusion query should be applied.</param>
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

/// <summary>Engine-independent shadow query used by analytical lighting and sight tests.</summary>
public interface ILightOcclusionQuery
{
    /// <summary>Returns whether a solid occluder blocks the segment.</summary>
    /// <param name="from">Segment start in world metres.</param>
    /// <param name="to">Segment end in world metres.</param>
    /// <returns>True when the segment is occluded.</returns>
    bool IsOccluded(Vector3 from, Vector3 to);
}

/// <summary>
/// Analytical sun, moon, and torch lighting with no viewport or GPU readback.
/// Source updates and exposure queries reuse internal storage and do not allocate.
/// </summary>
public sealed class LightRegistry
{
    private const float DirectionalQueryDistance = 128.0f;
    private readonly LightSourceContract[] _sources;

    /// <summary>Creates an empty registry with a fixed source capacity.</summary>
    /// <param name="capacity">Maximum number of simultaneously registered sources.</param>
    public LightRegistry(int capacity = 16)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity));
        }

        _sources = new LightSourceContract[capacity];
    }

    /// <summary>Gets the number of active sources.</summary>
    public int Count => _count;

    /// <summary>Gets active source values as a reusable read-only span.</summary>
    public ReadOnlySpan<LightSourceContract> Sources => _sources.AsSpan(0, _count);

    private int _count;

    /// <summary>Adds or replaces a directional sun or moon vector.</summary>
    /// <param name="kind">Sun or moon source kind.</param>
    /// <param name="direction">Direction from a surface toward the light.</param>
    /// <param name="intensity">Non-negative light intensity.</param>
    /// <param name="castsShadows">Whether shadow occlusion is evaluated.</param>
    public void SetDirectional(
        LightSourceKind kind,
        Vector3 direction,
        float intensity = 1.0f,
        bool castsShadows = true
    )
    {
        if (kind is not LightSourceKind.Sun and not LightSourceKind.Moon)
        {
            throw new ArgumentOutOfRangeException(nameof(kind));
        }

        ValidateVector(direction, nameof(direction));
        ValidateNonNegative(intensity, nameof(intensity));
        if (direction.LengthSquared() <= 0.000001f)
        {
            throw new ArgumentException("A directional light vector must be non-zero.", nameof(direction));
        }

        Vector3 normalized = Vector3.Normalize(direction);
        int id = kind == LightSourceKind.Sun ? 0 : 1;
        LightSourceContract source = new(
            id,
            kind,
            Vector3.Zero,
            normalized,
            0.0f,
            1.0f,
            intensity,
            castsShadows
        );
        int existing = FindDirectional(kind);
        if (existing >= 0)
        {
            _sources[existing] = source;
            return;
        }

        Add(source);
    }

    /// <summary>Adds or replaces a torch corresponding to an OmniLight3D.</summary>
    /// <param name="id">Stable torch identifier.</param>
    /// <param name="position">Torch position in world metres.</param>
    /// <param name="radius">Positive OmniLight3D radius in metres.</param>
    /// <param name="attenuation">Positive falloff exponent.</param>
    /// <param name="intensity">Non-negative light intensity.</param>
    /// <param name="castsShadows">Whether shadow occlusion is evaluated.</param>
    public void SetTorch(
        int id,
        Vector3 position,
        float radius,
        float attenuation,
        float intensity = 1.0f,
        bool castsShadows = true
    )
    {
        ValidateVector(position, nameof(position));
        ValidatePositive(radius, nameof(radius));
        ValidatePositive(attenuation, nameof(attenuation));
        ValidateNonNegative(intensity, nameof(intensity));
        LightSourceContract source = new(
            id,
            LightSourceKind.OmniTorch,
            position,
            Vector3.Zero,
            radius,
            attenuation,
            intensity,
            castsShadows
        );
        for (int index = 0; index < _count; index++)
        {
            if (_sources[index].Kind == LightSourceKind.OmniTorch && _sources[index].Id == id)
            {
                _sources[index] = source;
                return;
            }
        }

        Add(source);
    }

    /// <summary>Removes a torch without disturbing directional sources.</summary>
    /// <param name="id">Torch identifier to remove.</param>
    /// <returns>True when a source was removed.</returns>
    public bool RemoveTorch(int id)
    {
        for (int index = 0; index < _count; index++)
        {
            if (_sources[index].Kind != LightSourceKind.OmniTorch || _sources[index].Id != id)
            {
                continue;
            }

            int last = _count - 1;
            if (index != last)
            {
                _sources[index] = _sources[last];
            }

            _sources[last] = default;
            _count--;
            return true;
        }

        return false;
    }

    /// <summary>Removes every registered source.</summary>
    public void Clear()
    {
        Array.Clear(_sources, 0, _count);
        _count = 0;
    }

    /// <summary>Calculates clamped analytical exposure at a surface point.</summary>
    /// <param name="point">Surface position in world metres.</param>
    /// <param name="normal">Surface normal; its length does not affect the result.</param>
    /// <param name="occlusion">Optional engine-independent shadow query.</param>
    /// <returns>Exposure in the range zero through one.</returns>
    public float CalculateExposure(
        Vector3 point,
        Vector3 normal,
        ILightOcclusionQuery? occlusion = null
    )
    {
        ValidateVector(point, nameof(point));
        ValidateVector(normal, nameof(normal));
        Vector3 unitNormal = normal.LengthSquared() <= 0.000001f
            ? Vector3.Zero
            : Vector3.Normalize(normal);
        Vector3 rayStart = point + (unitNormal * 0.02f);
        float exposure = 0.0f;
        for (int index = 0; index < _count; index++)
        {
            LightSourceContract source = _sources[index];
            if (source.CastsShadows && occlusion is not null && IsOccluded(source, rayStart, point, occlusion))
            {
                continue;
            }

            if (source.Kind == LightSourceKind.OmniTorch)
            {
                exposure += TorchExposure(source, point, unitNormal);
            }
            else
            {
                float facing = MathF.Max(0.0f, Vector3.Dot(unitNormal, source.Direction));
                exposure += source.Intensity * facing;
            }
        }

        return Math.Clamp(exposure, 0.0f, 1.0f);
    }

    /// <summary>Calculates analytical visibility as one minus exposure.</summary>
    /// <param name="point">Surface position in world metres.</param>
    /// <param name="normal">Surface normal.</param>
    /// <param name="occlusion">Optional engine-independent shadow query.</param>
    /// <returns>Visibility in the range zero through one.</returns>
    public float CalculateVisibility(
        Vector3 point,
        Vector3 normal,
        ILightOcclusionQuery? occlusion = null
    ) => 1.0f - CalculateExposure(point, normal, occlusion);

    private static bool IsOccluded(
        LightSourceContract source,
        Vector3 rayStart,
        Vector3 point,
        ILightOcclusionQuery occlusion
    )
    {
        Vector3 rayEnd = source.Kind == LightSourceKind.OmniTorch
            ? source.Position
            : point + (source.Direction * DirectionalQueryDistance);
        return occlusion.IsOccluded(rayStart, rayEnd);
    }

    private static float TorchExposure(
        LightSourceContract source,
        Vector3 point,
        Vector3 normal
    )
    {
        Vector3 toLight = source.Position - point;
        float distanceSquared = toLight.LengthSquared();
        float radiusSquared = source.Radius * source.Radius;
        if (distanceSquared >= radiusSquared)
        {
            return 0.0f;
        }

        float distance = MathF.Sqrt(distanceSquared);
        float falloff = MathF.Pow(1.0f - (distance / source.Radius), source.Attenuation);
        float facing = distance <= 0.0001f
            ? 1.0f
            : MathF.Max(0.0f, Vector3.Dot(normal, toLight / distance));
        return source.Intensity * falloff * facing;
    }

    private int FindDirectional(LightSourceKind kind)
    {
        for (int index = 0; index < _count; index++)
        {
            if (_sources[index].Kind == kind)
            {
                return index;
            }
        }

        return -1;
    }

    private void Add(LightSourceContract source)
    {
        if (_count == _sources.Length)
        {
            throw new InvalidOperationException("LightRegistry source capacity was exceeded.");
        }

        _sources[_count] = source;
        _count++;
    }

    private static void ValidateVector(Vector3 value, string name)
    {
        if (!float.IsFinite(value.X) || !float.IsFinite(value.Y) || !float.IsFinite(value.Z))
        {
            throw new ArgumentOutOfRangeException(name);
        }
    }

    private static void ValidatePositive(float value, string name)
    {
        if (!float.IsFinite(value) || value <= 0.0f)
        {
            throw new ArgumentOutOfRangeException(name);
        }
    }

    private static void ValidateNonNegative(float value, string name)
    {
        if (!float.IsFinite(value) || value < 0.0f)
        {
            throw new ArgumentOutOfRangeException(name);
        }
    }
}
