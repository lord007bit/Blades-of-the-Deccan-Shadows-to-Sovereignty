namespace BladesOfTheDeccan.Game.Tests;

using System;
using System.Threading.Tasks;
using BladesOfTheDeccan.Core.Crowd;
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
    public async Task VatPoolUsesFixedBuffersAndCompletesWorkerBatches()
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
            for (int index = 0; index < 24 && crowd.CrowdSnapshot.TickCount <= initialTick; index++)
            {
                await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.ProcessFrame);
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
    public async Task VatPhysicsCallbackHasZeroManagedAllocationAfterWarmup()
    {
        var crowd = new VatCrowdMultiMesh3D();
        TestScene.AddChild(crowd);
        try
        {
            crowd.SetPhysicsProcess(false);
            for (int index = 0; index < 4; index++)
            {
                crowd._PhysicsProcess(0.016);
                await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.ProcessFrame);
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

                await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.ProcessFrame);
            }
        }
        finally
        {
            crowd.Free();
        }
    }

    [Test]
    public void VatPoolHonorsFixed220SlotCapacity()
    {
        var crowd = new VatCrowdMultiMesh3D { PoolSize = 220 };
        TestScene.AddChild(crowd);
        try
        {
            crowd.SetPhysicsProcess(false);
            MultiMesh? multiMesh = crowd.Multimesh;
            if (crowd.Capacity != 220 || multiMesh is null
                || multiMesh.InstanceCount != 220 || crowd.BufferCapacity != 220 * 20)
            {
                throw new InvalidOperationException("VAT crowd did not retain its fixed 220-slot buffers.");
            }
        }
        finally
        {
            crowd.Free();
        }
    }

    [Test]
    public void VatEngineReplacementDrainsWorkerAndCapturesNewState()
    {
        var crowd = new VatCrowdMultiMesh3D { SimulationEnabled = false };
        TestScene.AddChild(crowd);
        try
        {
            crowd.SetPhysicsProcess(false);
            crowd.SetEngine(new ConcentricCrowdEngine());
            crowd._PhysicsProcess(0.016);

            crowd.SetEngine(new ConcentricCrowdEngine());

            if (crowd.IsWorkerBusy || crowd.CrowdSnapshot.TickCount != 0
                || crowd.CrowdSnapshot.TierACount != 20 || crowd.CrowdSnapshot.TierBCount != 120
                || crowd.VisibleFighterCount != 140)
            {
                throw new InvalidOperationException("VAT engine replacement retained stale worker or crowd state.");
            }

            crowd.DrainWorker();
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
        crowd.DrainWorker();
        if (crowd.IsWorkerBusy)
        {
            throw new InvalidOperationException("VAT teardown left a worker task active.");
        }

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
