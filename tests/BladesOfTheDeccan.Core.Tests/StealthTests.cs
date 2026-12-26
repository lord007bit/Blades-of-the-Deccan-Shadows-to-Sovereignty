namespace BladesOfTheDeccan.Core.Tests;

using System;
using System.Numerics;
using BladesOfTheDeccan.Core.Stealth;
using Xunit;

public sealed class StealthTests
{
    [Fact]
    public void LightRegistryCombinesDirectionalAndTorchExposure()
    {
        var registry = new LightRegistry();
        registry.SetDirectional(LightSourceKind.Sun, new Vector3(0.0f, 1.0f, 0.0f), 0.4f);
        registry.SetTorch(7, new Vector3(0.0f, 2.0f, 0.0f), 4.0f, 2.0f, 0.8f);

        float exposure = registry.CalculateExposure(Vector3.Zero, Vector3.UnitY);
        float expectedTorch = 0.8f * MathF.Pow(0.5f, 2.0f);
        Assert.Equal(0.4f + expectedTorch, exposure, 4);
        Assert.Equal(1.0f - exposure, registry.CalculateVisibility(Vector3.Zero, Vector3.UnitY), 4);

        registry.SetDirectional(LightSourceKind.Sun, Vector3.UnitZ, 0.2f);
        Assert.Equal(2, registry.Count);
        Assert.Equal(expectedTorch, registry.CalculateExposure(Vector3.Zero, Vector3.UnitY), 4);
    }

    [Fact]
    public void LightRegistryHonoursRadiusShadowsAndRemoval()
    {
        var registry = new LightRegistry();
        registry.SetTorch(1, new Vector3(0.0f, 3.0f, 0.0f), 2.0f, 1.0f);
        Assert.Equal(0.0f, registry.CalculateExposure(Vector3.Zero, Vector3.UnitY));

        registry.SetTorch(1, new Vector3(0.0f, 1.0f, 0.0f), 2.0f, 1.0f);
        var blocked = new TestOcclusionQuery(true);
        Assert.Equal(0.0f, registry.CalculateExposure(Vector3.Zero, Vector3.UnitY, blocked));
        Assert.True(registry.RemoveTorch(1));
        Assert.False(registry.RemoveTorch(1));
        Assert.Equal(0, registry.Count);

        registry.SetDirectional(LightSourceKind.Moon, Vector3.UnitY);
        registry.Clear();
        Assert.Equal(0, registry.Count);
    }

    [Fact]
    public void LightExposureHotPathDoesNotAllocate()
    {
        var registry = new LightRegistry();
        registry.SetDirectional(LightSourceKind.Sun, Vector3.UnitY, 0.3f);
        registry.SetTorch(4, new Vector3(1.0f, 2.0f, 0.0f), 5.0f, 1.5f, 0.7f);
        var occlusion = new TestOcclusionQuery(false);
        _ = registry.CalculateExposure(Vector3.Zero, Vector3.UnitY, occlusion);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int iteration = 0; iteration < 128; iteration++)
        {
            _ = registry.CalculateExposure(Vector3.Zero, Vector3.UnitY, occlusion);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void GuardAccumulatesExposureAndInvestigatesLastKnownPosition()
    {
        var guard = new GuardPerceptionAgent(
            1,
            Vector3.Zero,
            Vector3.Negate(Vector3.UnitZ),
            suspicionThreshold: 0.20f,
            alertThreshold: 0.40f,
            investigationSeconds: 2.0f
        );
        var visible = new GuardPerceptionInput(9, new Vector3(0.0f, 0.0f, -2.0f), 1.0f, 0.25f, true);

        Assert.Equal(GuardPerceptionState.Suspicious, guard.Update(visible));
        Assert.Equal(GuardPerceptionState.Alerted, guard.Update(visible));
        Vector3 lastKnown = guard.LastKnownPosition;

        var lost = new GuardPerceptionInput(9, lastKnown, 0.0f, 1.0f, false);
        Assert.Equal(GuardPerceptionState.Alerted, guard.Update(lost));
        Assert.Equal(lastKnown, guard.LastKnownPosition);
        Assert.Equal(GuardPerceptionState.Suspicious, guard.Update(lost));
        Assert.Equal(GuardPerceptionState.Suspicious, guard.Update(lost));
        Assert.Equal(GuardPerceptionState.Unaware, guard.Update(lost));
        Assert.Equal(GuardPerceptionState.Unaware, guard.Update(lost));
    }

    [Fact]
    public void GuardSightConeRangeAndOcclusionAreEnforced()
    {
        var guard = new GuardPerceptionAgent(1, Vector3.Zero, Vector3.Negate(Vector3.UnitZ));
        var behind = new GuardPerceptionInput(1, Vector3.UnitZ, 1.0f, 1.0f, true);
        Assert.Equal(GuardPerceptionState.Unaware, guard.Update(behind));

        var distant = new GuardPerceptionInput(1, new Vector3(0.0f, 0.0f, -30.0f), 1.0f, 1.0f, true);
        Assert.Equal(GuardPerceptionState.Unaware, guard.Update(distant));

        var visible = new GuardPerceptionInput(1, new Vector3(0.0f, 0.0f, -2.0f), 1.0f, 1.0f, true);
        Assert.Equal(GuardPerceptionState.Alerted, guard.Update(visible, new TestOcclusionQuery(false)));
        guard.Reset();
        Assert.Equal(GuardPerceptionState.Unaware, guard.Update(visible, new TestOcclusionQuery(true)));
    }

    [Fact]
    public void GuardGroupPropagatesOnlyNearbyAlarms()
    {
        var guards = new[]
        {
            new GuardPerceptionAgent(1, Vector3.Zero, Vector3.Negate(Vector3.UnitZ)),
            new GuardPerceptionAgent(2, new Vector3(2.0f, 0.0f, 0.0f), Vector3.Negate(Vector3.UnitZ)),
            new GuardPerceptionAgent(3, new Vector3(30.0f, 0.0f, 0.0f), Vector3.Negate(Vector3.UnitZ)),
        };
        var system = new GuardPerceptionSystem(guards);

        Assert.Equal(1, system.PropagateLocalAlarm(0, Vector3.Zero, 5.0f));
        Assert.Equal(GuardPerceptionState.Alerted, guards[1].State);
        Assert.Equal(GuardPerceptionState.Unaware, guards[2].State);

        var inputs = new GuardPerceptionInput[guards.Length];
        system.Update(inputs);
        Assert.Equal(3, system.Count);
    }

    [Fact]
    public void AcousticInvestigationIsSuspiciousNotAutomaticAlarm()
    {
        var guard = new GuardPerceptionAgent(1, Vector3.Zero, Vector3.Negate(Vector3.UnitZ));
        guard.Investigate(new Vector3(2.0f, 0.0f, 1.0f));
        Assert.Equal(GuardPerceptionState.Suspicious, guard.State);
        Assert.Equal(new Vector3(2.0f, 0.0f, 1.0f), guard.LastKnownPosition);
        guard.Alert(Vector3.Zero);
        guard.Investigate(new Vector3(4.0f, 0.0f, 0.0f));
        Assert.Equal(GuardPerceptionState.Alerted, guard.State);
        Assert.Equal(Vector3.Zero, guard.LastKnownPosition);
    }

    [Fact]
    public void GuardPerceptionHotPathDoesNotAllocate()
    {
        var guard = new GuardPerceptionAgent(1, Vector3.Zero, Vector3.Negate(Vector3.UnitZ));
        var input = new GuardPerceptionInput(2, new Vector3(0.0f, 0.0f, -2.0f), 0.1f, 0.016f, true);
        _ = guard.Update(input);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int iteration = 0; iteration < 128; iteration++)
        {
            _ = guard.Update(input);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    private sealed class TestOcclusionQuery(bool blocked) : ILightOcclusionQuery
    {
        public bool IsOccluded(Vector3 start, Vector3 destination) => blocked;
    }
}
