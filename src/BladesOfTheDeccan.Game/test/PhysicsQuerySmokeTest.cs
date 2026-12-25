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
        var host = new Node3D();
        TestScene.AddChild(host);
        try
        {
            using var rayParameters = new PhysicsRayQueryParameters3D
            {
                From = Vector3.Zero,
                To = Vector3.Down,
            };
            using var rayResult = new PhysicsIntersectRayResult3D();
            using var shape = new SphereShape3D { Radius = 0.5f };
            using var shapeParameters = new PhysicsShapeQueryParameters3D
            {
                Shape = shape,
                Transform = Transform3D.Identity,
            };
            using var shapeResult = new PhysicsIntersectShapeResult3D();

            PhysicsDirectSpaceState3D space = host.GetWorld3D().DirectSpaceState;
            bool rayHit = space.IntersectRayInto(rayParameters, rayResult);
            bool shapeHit = space.IntersectShapeInto(shapeParameters, shapeResult);
            if (rayHit || shapeHit)
            {
                GD.Print("Physics query smoke test observed a collision.");
            }
        }
        finally
        {
            host.Free();
        }
    }
}
