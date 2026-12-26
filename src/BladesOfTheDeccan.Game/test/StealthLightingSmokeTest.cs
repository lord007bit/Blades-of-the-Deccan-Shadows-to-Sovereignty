namespace BladesOfTheDeccan.Game.Tests;

using System;
using System.Reflection;
using BladesOfTheDeccan.Core.Stealth;
using BladesOfTheDeccan.Game.Rendering;
using Chickensoft.GoDotTest;
using Godot;

public sealed class StealthLightingSmokeTest : TestClass
{
    public StealthLightingSmokeTest(Node testScene)
        : base(testScene)
    {
    }

    [Test]
    public void ReusableLightQueriesDoNotAllocateAndDispose()
    {
        var controller = new StealthLightingController();
        TestScene.AddChild(controller);
        try
        {
            controller.SetDirectional(LightSourceKind.Sun, Vector3.Up, 0.4f);
            controller.SetTorch(1, new Vector3(0.0f, 2.0f, 0.0f), 4.0f, 1.5f, 0.7f);
            controller.SetExposureSample(0, Vector3.Zero, Vector3.Up);
            controller._PhysicsProcess(0.016);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int iteration = 0; iteration < 32; iteration++)
            {
                controller._PhysicsProcess(0.016);
            }

            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            if (allocated != 0)
            {
                throw new InvalidOperationException($"Stealth lighting allocated {allocated} bytes over 32 physics updates.");
            }
        }
        finally
        {
            controller.Free();
        }

        FieldInfo? parameters = typeof(StealthLightingController).GetField(
            "_rayParameters",
            BindingFlags.Instance | BindingFlags.NonPublic
        );
        FieldInfo? result = typeof(StealthLightingController).GetField(
            "_rayResult",
            BindingFlags.Instance | BindingFlags.NonPublic
        );
        if (parameters?.GetValue(controller) is not null || result?.GetValue(controller) is not null)
        {
            throw new InvalidOperationException("Stealth lighting query wrappers were not disposed.");
        }
    }

    [Test]
    public void TorchRegistrationSynchronizesOmniLight()
    {
        var controller = new StealthLightingController();
        TestScene.AddChild(controller);
        try
        {
            var light = new OmniLight3D();
            controller.RegisterTorch(4, light, 1.7f);
            controller.SetTorch(4, new Vector3(1.0f, 2.0f, 3.0f), 5.0f, 1.7f, 0.8f);
            if (light.OmniRange != 5.0f || light.LightEnergy != 0.8f || light.Position != new Vector3(1.0f, 2.0f, 3.0f))
            {
                throw new InvalidOperationException("OmniLight3D did not synchronize with LightRegistry.");
            }
        }
        finally
        {
            controller.Free();
        }
    }
}
