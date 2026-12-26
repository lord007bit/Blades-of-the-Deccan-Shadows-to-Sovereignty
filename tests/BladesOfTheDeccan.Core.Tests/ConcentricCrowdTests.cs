namespace BladesOfTheDeccan.Core.Tests;

using System;
using System.Numerics;
using BladesOfTheDeccan.Core.Crowd;
using Xunit;

public sealed class ConcentricCrowdTests
{
    [Fact]
    public void DefaultCrowdPreallocatesTwentyFullAiAndOneHundredTwentyInstancedFighters()
    {
        var engine = new ConcentricCrowdEngine();
        CrowdSnapshot snapshot = engine.Snapshot;

        Assert.Equal(180, engine.Capacity);
        Assert.Equal(20, snapshot.TierACount);
        Assert.Equal(120, snapshot.TierBCount);
        Assert.Equal(0, snapshot.TierCCount);
        Assert.Equal(40, snapshot.ReserveCount);
        Assert.True(snapshot.TierBCount >= ConcentricCrowdEngine.TierBMinimum);
        Assert.True(engine.Banners.Length > 0);
    }

    [Fact]
    public void ConfigurationRejectsTierBoundariesOutsideTheContract()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ConcentricCrowdEngine(
            new CrowdConfiguration(21, 120, 40, 0, 120)
        ));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ConcentricCrowdEngine(
            new CrowdConfiguration(20, 99, 40, 0, 99)
        ));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ConcentricCrowdEngine(
            new CrowdConfiguration(20, 120, 40, 21, 120)
        ));
    }

    [Fact]
    public void PromotionRequiresContinuousHysteresisAndNeverExceedsTierACapacity()
    {
        var engine = new ConcentricCrowdEngine(new CrowdConfiguration(1, 100, 10, 0, 100));
        IsolateExcept(engine, 0, 1);
        engine.SetFighterPose(0, Vector3.Zero, Vector3.Zero, -Vector3.UnitZ);
        engine.SetFighterPose(1, Vector3.UnitX, Vector3.Zero, -Vector3.UnitZ);

        engine.Tick(0.50f, Vector3.Zero);
        Assert.Equal(0, engine.Snapshot.TierACount);
        engine.Tick(0.30f, Vector3.Zero);
        Assert.Equal(1, engine.Snapshot.TierACount);
        Assert.Equal(1, engine.Snapshot.TierAPromotions);
        Assert.Equal(99, engine.Snapshot.TierBCount);

        engine.SetFighterPose(0, new Vector3(100.0f, 0.0f, 0.0f), Vector3.Zero, -Vector3.UnitZ);
        engine.Tick(1.0f, Vector3.Zero);
        Assert.Equal(1, engine.Snapshot.TierACount);
        engine.Tick(0.30f, Vector3.Zero);
        Assert.Equal(0, engine.Snapshot.TierACount);
        Assert.Equal(1, engine.Snapshot.TierADemotions);
        Assert.Equal(100, engine.Snapshot.TierBCount);
    }

    [Fact]
    public void LeavingPromotionRadiusResetsTheHysteresisTimer()
    {
        var engine = new ConcentricCrowdEngine(new CrowdConfiguration(1, 100, 10, 0, 100));
        IsolateExcept(engine, 0);
        engine.SetFighterPose(0, Vector3.Zero, Vector3.Zero, -Vector3.UnitZ);
        engine.Tick(0.50f, Vector3.Zero);
        engine.SetFighterPose(0, new Vector3(100.0f, 0.0f, 0.0f), Vector3.Zero, -Vector3.UnitZ);
        engine.Tick(0.10f, Vector3.Zero);
        engine.SetFighterPose(0, Vector3.Zero, Vector3.Zero, -Vector3.UnitZ);
        engine.Tick(0.30f, Vector3.Zero);
        Assert.Equal(0, engine.Snapshot.TierACount);
        engine.Tick(0.50f, Vector3.Zero);
        Assert.Equal(1, engine.Snapshot.TierACount);
    }

    [Fact]
    public void FullInnerTierKeepsAdditionalCloseFightersInTierB()
    {
        var engine = new ConcentricCrowdEngine(new CrowdConfiguration(20, 120, 40, 0, 120));
        for (int index = 0; index < 120; index++)
        {
            engine.SetFighterPose(index, Vector3.Zero, Vector3.Zero, -Vector3.UnitZ);
        }

        engine.Tick(2.0f, Vector3.Zero);
        Assert.Equal(20, engine.Snapshot.TierACount);
        Assert.True(engine.Snapshot.TierACount <= ConcentricCrowdEngine.TierALimit);
        Assert.Equal(100, engine.Snapshot.TierBCount);
    }

    [Fact]
    public void DemotionDoesNotOverflowAFullTierB()
    {
        var engine = new ConcentricCrowdEngine();
        engine.SetFighterPose(0, new Vector3(100.0f, 0.0f, 0.0f), Vector3.Zero, -Vector3.UnitZ);
        engine.Tick(1.30f, Vector3.Zero);

        Assert.Equal(19, engine.Snapshot.TierACount);
        Assert.Equal(120, engine.Snapshot.TierBCount);
        Assert.Equal(1, engine.Snapshot.TierCCount);
        Assert.Equal(1, engine.Snapshot.TierADemotions);
    }

    [Fact]
    public void ReserveAndArrowPoolsReuseSlotsWithoutGrowth()
    {
        var engine = new ConcentricCrowdEngine();
        int capacity = engine.Capacity;
        Assert.True(engine.Despawn(0));
        Assert.False(engine.Despawn(0));
        Assert.Equal(41, engine.Snapshot.ReserveCount);
        Assert.True(engine.Reserve(0, new Vector3(60.0f, 0.0f, 0.0f)));
        Assert.Equal(1, engine.Snapshot.TierCCount);
        Assert.Equal(40, engine.Snapshot.ReserveCount);
        Assert.Equal(capacity, engine.Capacity);

        for (int index = 0; index < 64; index++)
        {
            Assert.True(engine.TryFireArrow(Vector3.Zero, Vector3.UnitZ * 10.0f));
        }

        Assert.False(engine.TryFireArrow(Vector3.Zero, Vector3.UnitZ));
        engine.Tick(1.0f, Vector3.Zero);
        Assert.True(engine.TryFireArrow(Vector3.Zero, Vector3.UnitZ));
        Assert.Equal(capacity, engine.Capacity);
    }

    [Fact]
    public void LargeStepsKeepClipFramesAndPositionsFinite()
    {
        var engine = new ConcentricCrowdEngine();
        engine.Tick(10.0f, Vector3.Zero);
        for (int index = 0; index < engine.Fighters.Length; index++)
        {
            CrowdFighter fighter = engine.Fighters[index];
            Assert.True(fighter.ClipFrame >= 0);
            Assert.True(fighter.ClipFrame < 24);
            Assert.True(float.IsFinite(fighter.Position.X));
            Assert.True(float.IsFinite(fighter.Position.Y));
            Assert.True(float.IsFinite(fighter.Position.Z));
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => engine.Tick(-0.1f, Vector3.Zero));
    }

    [Fact]
    public void IdenticalInputsProduceIdenticalCrowdStates()
    {
        var first = new ConcentricCrowdEngine();
        var second = new ConcentricCrowdEngine();
        for (int tick = 0; tick < 12; tick++)
        {
            first.Tick(0.016f, Vector3.Zero);
            second.Tick(0.016f, Vector3.Zero);
        }

        Assert.Equal(first.Snapshot, second.Snapshot);
        for (int index = 0; index < first.Capacity; index++)
        {
            Assert.Equal(first.GetFighter(index), second.GetFighter(index));
        }
    }

    [Fact]
    public void SteadyStateCrowdTickDoesNotAllocate()
    {
        var engine = new ConcentricCrowdEngine();
        for (int index = 0; index < 4; index++)
        {
            engine.Tick(0.016f, Vector3.Zero);
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int index = 0; index < 32; index++)
        {
            engine.Tick(0.016f, Vector3.Zero);
        }

        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(0L, allocated);
        Assert.Equal(180, engine.Capacity);
    }

    private static void IsolateExcept(ConcentricCrowdEngine engine, params int[] keep)
    {
        for (int index = 0; index < 100; index++)
        {
            if (Array.IndexOf(keep, index) >= 0)
            {
                continue;
            }

            engine.SetFighterPose(index, new Vector3(100.0f + index, 0.0f, 0.0f), Vector3.Zero, -Vector3.UnitZ);
        }
    }
}
