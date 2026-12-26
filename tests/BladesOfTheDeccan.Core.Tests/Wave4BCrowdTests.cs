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

    private static int ActiveCount(CrowdSnapshot snapshot) =>
        snapshot.TierACount + snapshot.TierBCount + snapshot.TierCCount;
}
