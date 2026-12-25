namespace BladesOfTheDeccan.Game.Tests;

using System;
using Chickensoft.GoDotTest;
using Godot;

public sealed class PhysicsQuerySmokeTest : TestClass
{
    public PhysicsQuerySmokeTest(Node testScene)
        : base(testScene)
    {
    }

    [Test]
    public void ReusableQueriesCompileAndDispose()
    {
        AssertLockedSignatures();
        var host = new Node3D();
        TestScene.AddChild(host);
        try
        {
            var rayParameters = new PhysicsRayQueryParameters3D
            {
                From = Vector3.Zero,
                To = Vector3.Down,
            };
            var rayResult = new PhysicsIntersectRayResult3D();
            var shape = new SphereShape3D { Radius = 0.5f };
            var shapeParameters = new PhysicsShapeQueryParameters3D
            {
                Shape = shape,
                Transform = Transform3D.Identity,
            };
            var shapeResult = new PhysicsIntersectShapeResult3D();

            using (rayParameters)
            using (rayResult)
            using (shape)
            using (shapeParameters)
            using (shapeResult)
            {
                PhysicsDirectSpaceState3D space = host.GetWorld3D().DirectSpaceState;
                bool rayHit = space.IntersectRayInto(rayParameters, rayResult);
                bool shapeHit = space.IntersectShapeInto(shapeParameters, shapeResult);
                if (rayHit || shapeHit)
                {
                    GD.Print("Physics query smoke test observed a collision.");
                }
            }

            AssertDisposed(rayParameters);
            AssertDisposed(rayResult);
            AssertDisposed(shape);
            AssertDisposed(shapeParameters);
            AssertDisposed(shapeResult);
        }
        finally
        {
            host.Free();
        }
    }

    private static void AssertLockedSignatures()
    {
        AssertSignature(nameof(PhysicsDirectSpaceState3D.IntersectRayInto), typeof(PhysicsRayQueryParameters3D), typeof(PhysicsIntersectRayResult3D));
        AssertSignature(nameof(PhysicsDirectSpaceState3D.IntersectPointInto), typeof(PhysicsPointQueryParameters3D), typeof(PhysicsIntersectPointResult3D));
        AssertSignature(nameof(PhysicsDirectSpaceState3D.IntersectShapeInto), typeof(PhysicsShapeQueryParameters3D), typeof(PhysicsIntersectShapeResult3D));
        AssertSignature(nameof(PhysicsDirectSpaceState3D.CastMotionInto), typeof(PhysicsShapeQueryParameters3D), typeof(PhysicsCastMotionResult3D));
        AssertSignature(nameof(PhysicsDirectSpaceState3D.CollideShapeInto), typeof(PhysicsShapeQueryParameters3D), typeof(PhysicsCollideShapeResult3D));
        AssertSignature(nameof(PhysicsDirectSpaceState3D.GetRestInfoInto), typeof(PhysicsShapeQueryParameters3D), typeof(PhysicsGetRestInfoResult3D));
    }

    private static void AssertSignature(string name, Type parametersType, Type resultType)
    {
        var method = typeof(PhysicsDirectSpaceState3D).GetMethod(name, new[] { parametersType, resultType });
        if (method is null || method.ReturnType != typeof(bool))
        {
            throw new InvalidOperationException($"GodotSharp signature mismatch: {name}.");
        }
    }

    private static void AssertDisposed(GodotObject value)
    {
        if (value.NativeInstance != IntPtr.Zero)
        {
            throw new InvalidOperationException($"{value.GetType().Name} was not disposed deterministically.");
        }
    }
}
