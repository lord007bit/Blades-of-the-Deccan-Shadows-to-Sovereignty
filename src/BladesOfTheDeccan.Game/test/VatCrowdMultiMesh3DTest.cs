namespace BladesOfTheDeccan.Game.Tests;

using System;
using BladesOfTheDeccan.Game.Rendering;
using Chickensoft.GoDotTest;
using Godot;

public sealed class VatCrowdMultiMesh3DTest : TestClass
{
    public VatCrowdMultiMesh3DTest(Node testScene)
        : base(testScene)
    {
    }

    [Test]
    public void VatPoolUsesFixedBuffersAndCompletesWorkerBatches()
    {
        var crowd = new VatCrowdMultiMesh3D();
        TestScene.AddChild(crowd);
        try
        {
            crowd.SetPhysicsProcess(false);
            MultiMesh? multiMesh = crowd.Multimesh;
            if (crowd.Capacity != 180 || multiMesh is null
                || multiMesh.InstanceCount != 180
                || !multiMesh.UseColors || !multiMesh.UseCustomData)
            {
                throw new InvalidOperationException("VAT crowd did not preallocate its fixed MultiMesh contract.");
            }

            if (crowd.VisibleFighterCount < 120 || crowd.CrowdSnapshot.TierBCount < 100)
            {
                throw new InvalidOperationException("VAT crowd did not allocate the 120+ fighter Tier B crowd.");
            }

            crowd._PhysicsProcess(0.016);
            ulong initialTick = crowd.CrowdSnapshot.TickCount;
            for (int index = 0; index < 24; index++)
            {
                crowd._PhysicsProcess(0.0);
            }

            if (crowd.CrowdSnapshot.TickCount <= initialTick)
            {
                throw new InvalidOperationException("Tier B worker batches did not complete.");
            }

            if (multiMesh is null || multiMesh.InstanceCount != 180
                || crowd.BufferCapacity != 180 * 20)
            {
                throw new InvalidOperationException("Combat changed the fixed VAT buffer allocation.");
            }
        }
        finally
        {
            crowd.Free();
        }
    }

    [Test]
    public void VatPhysicsCallbackHasZeroManagedAllocationAfterWarmup()
    {
        var crowd = new VatCrowdMultiMesh3D();
        TestScene.AddChild(crowd);
        try
        {
            crowd.SetPhysicsProcess(false);
            for (int index = 0; index < 4; index++)
            {
                crowd._PhysicsProcess(0.016);
            }

            for (int index = 0; index < 12; index++)
            {
                crowd._PhysicsProcess(0.016);
                if (crowd.LastPhysicsAllocatedBytes != 0)
                {
                    throw new InvalidOperationException(
                        $"VAT physics allocated {crowd.LastPhysicsAllocatedBytes} B in a steady-state callback."
                    );
                }
            }
        }
        finally
        {
            crowd.Free();
        }
    }

    [Test]
    public void VatPoolTeardownWaitsForWorkersAndLeavesNoOrphanNodes()
    {
        long before = (long)Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount);
        var crowd = new VatCrowdMultiMesh3D();
        TestScene.AddChild(crowd);
        crowd.SetPhysicsProcess(false);
        crowd._PhysicsProcess(0.016);
        crowd.Free();
        long after = (long)Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount);
        if (after != before)
        {
            throw new InvalidOperationException(
                $"VAT crowd teardown changed orphan count from {before} to {after}."
            );
        }
    }
}
