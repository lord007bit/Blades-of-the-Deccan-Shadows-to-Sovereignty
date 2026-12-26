namespace BladesOfTheDeccan.Core.Tests;

using System;
using System.Numerics;
using BladesOfTheDeccan.Core.Audio;
using BladesOfTheDeccan.Core.Combat;
using BladesOfTheDeccan.Core.Squad;
using BladesOfTheDeccan.Core.Stealth;
using Xunit;

public sealed class MavlaSquadTests
{
    [Fact]
    public void OrdersProduceDeterministicFormationsAndRevisions()
    {
        var machine = new MavlaSquadStateMachine();
        machine.IssueOrder(
            MavlaCommand.FlankAmbush,
            new Vector3(2.0f, 0.0f, 3.0f),
            Vector3.UnitX,
            new Vector3(8.0f, 0.0f, 3.0f)
        );

        Assert.Equal(MavlaCommand.FlankAmbush, machine.Command);
        Assert.Equal(MavlaSquadPhase.Flanking, machine.Phase);
        Assert.Equal(1UL, machine.Revision);
        Assert.Equal(4, machine.Anchors.Length);
        for (int index = 0; index < machine.Anchors.Length; index++)
        {
            Assert.Equal(index, machine.Anchors[index].UnitIndex);
            Assert.True(float.IsFinite(machine.Anchors[index].Position.X));
        }

        machine.IssueOrder(MavlaCommand.Volley, Vector3.Zero, -Vector3.UnitZ, -Vector3.UnitZ * 10.0f);
        Assert.Equal(2UL, machine.Revision);
        Assert.Equal(2, machine.Orders.Count);
        Span<MavlaSquadOrder> orders = stackalloc MavlaSquadOrder[2];
        Assert.Equal(2, machine.Orders.Read(orders));
        Assert.Equal(MavlaCommand.FlankAmbush, orders[0].Command);
        Assert.Equal(MavlaCommand.Volley, orders[1].Command);
    }

    [Fact]
    public void VolleyCadenceIsDeterministicAndPublishesAcousticCues()
    {
        var acoustics = new AcousticBus();
        var machine = new MavlaSquadStateMachine(acoustics: acoustics);
        MavlaUnitFrame[] frames = Frames();
        machine.IssueOrder(MavlaCommand.Volley, Vector3.Zero, -Vector3.UnitZ, -Vector3.UnitZ * 10.0f);

        machine.Tick(0.10f, frames);
        Assert.Equal(1, machine.SalvoCount);
        Assert.Equal(MavlaSquadPhase.VolleyRecovery, machine.Phase);
        machine.Tick(1.25f, frames);
        Assert.Equal(2, machine.SalvoCount);
        Assert.True(machine.VolleyRemainingSeconds > 0.0f);

        var repeated = new MavlaSquadStateMachine(acoustics: new AcousticBus());
        repeated.IssueOrder(MavlaCommand.Volley, Vector3.Zero, -Vector3.UnitZ, -Vector3.UnitZ * 10.0f);
        repeated.Tick(0.10f, frames);
        repeated.Tick(1.25f, frames);
        Assert.Equal(machine.SalvoCount, repeated.SalvoCount);
        Assert.Equal(machine.VolleyRemainingSeconds, repeated.VolleyRemainingSeconds);
    }

    [Fact]
    public void ShadowStealthHoldsFireAndRespondsToExposureAndSound()
    {
        var lights = new LightRegistry();
        lights.SetDirectional(LightSourceKind.Sun, Vector3.UnitY);
        var acoustics = new AcousticBus();
        var machine = new MavlaSquadStateMachine(lights: lights, acoustics: acoustics);
        MavlaUnitFrame[] frames = Frames();
        machine.IssueOrder(MavlaCommand.ShadowStealth, Vector3.Zero, -Vector3.UnitZ, -Vector3.UnitZ * 5.0f);

        Assert.True(machine.HoldFire);
        machine.Tick(0.10f, frames);
        Assert.True(machine.IsCompromised);
        Assert.True(machine.GetExposure(0) > 0.65f);

        for (int index = 0; index < frames.Length; index++)
        {
            frames[index] = frames[index] with { IsCovered = true };
        }

        acoustics.Clear();
        machine.Tick(0.10f, frames);
        Assert.False(machine.IsCompromised);
        acoustics.Publish(AcousticEvent.SwordClash(7, Vector3.Zero));
        machine.Tick(0.10f, frames);
        Assert.True(machine.IsCompromised);
    }

    [Fact]
    public void PerceptionAndAttackTokensUseExistingWaveServices()
    {
        var guard = new GuardPerceptionAgent(1, Vector3.Zero, -Vector3.UnitZ);
        var perception = new GuardPerceptionSystem(new[] { guard });
        var tokens = new AttackTokenCoordinator(capacity: 1);
        var machine = new MavlaSquadStateMachine(
            attackTokens: tokens,
            perception: perception
        );
        GuardPerceptionInput[] inputs =
        {
            new GuardPerceptionInput(9, -Vector3.UnitZ * 5.0f, 1.0f, 1.0f, true),
        };

        machine.UpdatePerception(inputs);
        Assert.Equal(GuardPerceptionState.Alerted, guard.State);
        Assert.True(machine.IsCompromised);
        Assert.True(machine.TryAcquireAttackToken(42));
        Assert.False(machine.TryAcquireAttackToken(43));
        machine.ReleaseAttackToken(42);
        Assert.True(machine.TryAcquireAttackToken(43));
    }

    [Fact]
    public void SteadyStateSquadTickDoesNotAllocate()
    {
        var machine = new MavlaSquadStateMachine();
        MavlaUnitFrame[] frames = Frames();
        machine.Tick(0.016f, frames);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int index = 0; index < 32; index++)
        {
            machine.Tick(0.016f, frames);
        }

        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(0L, allocated);
    }

    private static MavlaUnitFrame[] Frames()
    {
        var frames = new MavlaUnitFrame[4];
        for (int index = 0; index < frames.Length; index++)
        {
            frames[index] = new MavlaUnitFrame(
                new Vector3(index * 0.5f, 0.0f, 0.0f),
                Vector3.UnitY,
                false
            );
        }

        return frames;
    }
}
