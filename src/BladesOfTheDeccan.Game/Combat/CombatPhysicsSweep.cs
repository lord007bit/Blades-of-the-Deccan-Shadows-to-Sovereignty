namespace BladesOfTheDeccan.Game.Combat;

using System;
using Godot;

/// <summary>Reusable zero-allocation physics sweep for active combat frames.</summary>
public sealed class CombatPhysicsSweep : IDisposable
{
    private SphereShape3D? _shape;
    private PhysicsShapeQueryParameters3D? _parameters;
    private PhysicsIntersectShapeResult3D? _result;

    /// <summary>Creates caller-owned Godot query wrappers on the main thread.</summary>
    public CombatPhysicsSweep()
    {
        _shape = new SphereShape3D { Radius = 0.35f };
        _parameters = new PhysicsShapeQueryParameters3D
        {
            Shape = _shape,
            CollideWithBodies = true,
            CollideWithAreas = false,
            CollisionMask = 2,
        };
        _result = new PhysicsIntersectShapeResult3D { MaxIntersections = 8 };
    }

    /// <summary>Queries enemy bodies around a world-space point.</summary>
    /// <param name="space">Engine-owned direct space state; not disposed by this type.</param>
    /// <param name="center">Sweep center in world space.</param>
    /// <param name="radius">Sweep radius in meters.</param>
    /// <returns>Number of intersections written into the reusable result.</returns>
    public int Query(PhysicsDirectSpaceState3D space, Vector3 center, float radius)
    {
        ArgumentNullException.ThrowIfNull(space);
        if (_shape is null || _parameters is null || _result is null)
        {
            throw new ObjectDisposedException(nameof(CombatPhysicsSweep));
        }

        _shape.Radius = radius;
        _parameters.Transform = new Transform3D(Basis.Identity, center);
        bool hit = space.IntersectShapeInto(_parameters, _result);
        return hit ? _result.GetIntersectionCount() : 0;
    }

    /// <summary>Gets a target identifier from a reusable shape result.</summary>
    /// <param name="intersectionIndex">Zero-based intersection index.</param>
    /// <returns>Engine-independent numeric target identifier.</returns>
    public ulong GetTargetId(int intersectionIndex)
    {
        if (_result is null)
        {
            throw new ObjectDisposedException(nameof(CombatPhysicsSweep));
        }

        return (ulong)_result.GetColliderId(intersectionIndex);
    }

    /// <summary>Disposes all caller-owned query wrappers.</summary>
    public void Dispose()
    {
        _parameters?.Dispose();
        _result?.Dispose();
        _shape?.Dispose();
        _parameters = null;
        _result = null;
        _shape = null;
        GC.SuppressFinalize(this);
    }
}
