namespace BladesOfTheDeccan.Core.Tests;

using System.Numerics;
using BladesOfTheDeccan.Core.Crowd;
using Xunit;

public sealed class Wave4BCrowdTests
{
    [Fact]
    public void SiegeActivationAndResetReuseTheFixedPool()
    {
        var engine = new ConcentricCrowdEngine(new CrowdConfiguration(20, 100, 100, 20, 60));
        Assert.Equal(220, engine.Capacity);
        Assert.Equal(80, ActiveCount(engine.Snapshot));
        for (int index = 0; index < 40; index++)
        {
            Assert.True(engine.Activate(80 + index, BattlefieldTier.TierC, new Vector3(60.0f + index, 0.0f, 0.0f)));
        }

        Assert.Equal(120, ActiveCount(engine.Snapshot));
        Assert.Equal(60, engine.Snapshot.TierBCount);
        engine.Reset();
        Assert.Equal(220, engine.Capacity);
        Assert.Equal(80, ActiveCount(engine.Snapshot));
        Assert.Equal(140, engine.Snapshot.ReserveCount);
    }

    [Fact]
    public void TierCBattalionUpdatesAtTwoHz()
    {
        var engine = new ConcentricCrowdEngine(new CrowdConfiguration(20, 100, 100, 20, 60));
        Assert.True(engine.Activate(80, BattlefieldTier.TierC, new Vector3(60.0f, 0.0f, 0.0f)));
        engine.Tick(0.5f, Vector3.Zero);
        Vector3 initial = engine.GetFighter(80).Position;
        engine.Tick(0.25f, Vector3.Zero);
        Assert.Equal(initial, engine.GetFighter(80).Position);
        engine.Tick(0.25f, Vector3.Zero);
        Assert.NotEqual(initial, engine.GetFighter(80).Position);
    }

    [Fact]
    public void SiegeBandsUseEighteenAndFiftyFiveMetreTransitions()
    {
        var engine = new ConcentricCrowdEngine(new CrowdConfiguration(1, 100, 10, 0, 100, true));
        for (int index = 1; index < 100; index++)
        {
            engine.SetFighterPose(index, new Vector3(30.0f, 0.0f, 0.0f), Vector3.Zero, -Vector3.UnitZ);
        }

        engine.SetFighterPose(0, new Vector3(20.0f, 0.0f, 0.0f), Vector3.Zero, -Vector3.UnitZ);
        engine.Tick(0.8f, Vector3.Zero);
        Assert.Equal(BattlefieldTier.TierB, engine.GetFighter(0).Tier);
        engine.SetFighterPose(0, Vector3.Zero, Vector3.Zero, -Vector3.UnitZ);
        engine.Tick(0.8f, Vector3.Zero);
        Assert.Equal(BattlefieldTier.TierA, engine.GetFighter(0).Tier);
        engine.SetFighterPose(1, new Vector3(60.0f, 0.0f, 0.0f), Vector3.Zero, -Vector3.UnitZ);
        engine.Tick(1.3f, Vector3.Zero);
        Assert.Equal(BattlefieldTier.TierC, engine.GetFighter(1).Tier);
    }

    private static int ActiveCount(CrowdSnapshot snapshot) =>
        snapshot.TierACount + snapshot.TierBCount + snapshot.TierCCount;
}
