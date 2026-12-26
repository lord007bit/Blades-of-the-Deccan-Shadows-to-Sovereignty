namespace BladesOfTheDeccan.Game.Rendering;

using System;
using System.Collections.Generic;
using BladesOfTheDeccan.Core.Stealth;
using Godot;
using NumericsVector3 = System.Numerics.Vector3;

/// <summary>
/// Godot adapter for analytical Core lighting. Physics queries reuse their native
/// wrappers and no viewport texture or GPU readback is used.
/// </summary>
public partial class StealthLightingController : Node3D, ILightOcclusionQuery
{
    private const int MaxExposureSamples = 8;
    private readonly LightRegistry _registry = new();
    private readonly Dictionary<int, OmniLight3D> _torchNodes = new();
    private readonly Vector3[] _samplePoints = new Vector3[MaxExposureSamples];
    private readonly Vector3[] _sampleNormals = new Vector3[MaxExposureSamples];
    private readonly float[] _sampleExposure = new float[MaxExposureSamples];
    private readonly bool[] _sampleActive = new bool[MaxExposureSamples];
    private PhysicsRayQueryParameters3D? _rayParameters;
    private PhysicsIntersectRayResult3D? _rayResult;

    /// <summary>Gets the engine-independent registry owned by this adapter.</summary>
    public LightRegistry Registry => _registry;

    public override void _Ready()
    {
        _rayParameters = new PhysicsRayQueryParameters3D
        {
            CollisionMask = 4,
            CollideWithAreas = false,
            CollideWithBodies = true,
        };
        _rayResult = new PhysicsIntersectRayResult3D();
    }

    public override void _ExitTree()
    {
        _rayParameters?.Dispose();
        _rayResult?.Dispose();
        _rayParameters = null;
        _rayResult = null;
        _torchNodes.Clear();
        _registry.Clear();
        Array.Clear(_sampleActive);
    }

    /// <summary>Updates a directional sun or moon vector in Core.</summary>
    public void SetDirectional(
        LightSourceKind kind,
        Vector3 direction,
        float intensity = 1.0f,
        bool castsShadows = true
    ) => _registry.SetDirectional(kind, ToCore(direction), intensity, castsShadows);

    /// <summary>Registers or updates a torch and its corresponding OmniLight3D.</summary>
    public void SetTorch(
        int id,
        Vector3 position,
        float radius,
        float attenuation,
        float intensity = 1.0f,
        bool castsShadows = true
    )
    {
        _registry.SetTorch(id, ToCore(position), radius, attenuation, intensity, castsShadows);
        if (_torchNodes.TryGetValue(id, out OmniLight3D? light))
        {
            light.Position = position;
            light.OmniRange = radius;
            light.OmniAttenuation = attenuation;
            light.LightEnergy = intensity;
            light.ShadowEnabled = castsShadows;
        }
    }

    /// <summary>Associates a stable torch identifier with an OmniLight3D node.</summary>
    public void RegisterTorch(int id, OmniLight3D light, float attenuation = 1.0f)
    {
        ArgumentNullException.ThrowIfNull(light);
        if (light.GetParent() is not null && light.GetParent() != this)
        {
            throw new InvalidOperationException("A registered torch must be a child of this controller.");
        }

        if (light.GetParent() is null)
        {
            AddChild(light);
        }

        _torchNodes[id] = light;
        SetTorch(
            id,
            light.Position,
            light.OmniRange,
            attenuation,
            light.LightEnergy,
            light.ShadowEnabled
        );
    }

    /// <summary>Removes a torch from Core and disables its Godot light.</summary>
    /// <param name="id">Stable torch identifier.</param>
    /// <returns>True when the torch was registered.</returns>
    public bool RemoveTorch(int id)
    {
        bool removed = _registry.RemoveTorch(id);
        if (_torchNodes.TryGetValue(id, out OmniLight3D? light))
        {
            light.Visible = false;
            light.LightEnergy = 0.0f;
        }

        return removed;
    }

    /// <summary>Restores a previously registered torch's Godot light after re-lighting.</summary>
    /// <param name="id">Stable torch identifier.</param>
    public void ShowTorch(int id)
    {
        if (_torchNodes.TryGetValue(id, out OmniLight3D? light))
        {
            light.Visible = true;
            light.LightEnergy = 1.0f;
        }
    }

    /// <summary>Configures one fixed exposure sample evaluated during physics processing.</summary>
    public void SetExposureSample(int index, Vector3 point, Vector3 normal, bool active = true)
    {
        if (index < 0 || index >= MaxExposureSamples)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        _samplePoints[index] = point;
        _sampleNormals[index] = normal;
        _sampleActive[index] = active;
    }

    /// <summary>Gets the latest analytical exposure for a fixed sample.</summary>
    public float GetSampleExposure(int index)
    {
        if (index < 0 || index >= MaxExposureSamples)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        return _sampleExposure[index];
    }

    /// <summary>Samples analytical exposure with the reusable physics occlusion query.</summary>
    public float SampleExposure(Vector3 point, Vector3 normal)
    {
        return _registry.CalculateExposure(ToCore(point), ToCore(normal), this);
    }

    /// <summary>Runs fixed-sample exposure queries without per-frame managed allocation.</summary>
    public override void _PhysicsProcess(double delta)
    {
        _ = delta;
        for (int index = 0; index < MaxExposureSamples; index++)
        {
            if (_sampleActive[index])
            {
                _sampleExposure[index] = SampleExposure(_samplePoints[index], _sampleNormals[index]);
            }
        }
    }

    /// <summary>Checks a Core-space segment with the reusable Godot ray query.</summary>
    /// <param name="start">Segment start in Core world metres.</param>
    /// <param name="destination">Segment end in Core world metres.</param>
    /// <returns>True when a solid occluder blocks the segment.</returns>
    bool ILightOcclusionQuery.IsOccluded(NumericsVector3 start, NumericsVector3 destination) =>
        IsOccludedGodot(ToGodot(start), ToGodot(destination));

    private bool IsOccludedGodot(Vector3 start, Vector3 destination)
    {
        if (_rayParameters is null || _rayResult is null || !IsInsideTree() || start == destination)
        {
            return false;
        }

        _rayParameters.From = start;
        _rayParameters.To = destination;
        PhysicsDirectSpaceState3D space = GetWorld3D().DirectSpaceState;
        return space.IntersectRayInto(_rayParameters, _rayResult);
    }

    private static NumericsVector3 ToCore(Vector3 value) => new(value.X, value.Y, value.Z);

    private static Vector3 ToGodot(NumericsVector3 value) => new(value.X, value.Y, value.Z);
}
