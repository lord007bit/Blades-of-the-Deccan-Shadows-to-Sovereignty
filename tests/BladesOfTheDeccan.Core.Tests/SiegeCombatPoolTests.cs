namespace BladesOfTheDeccan.Core.Tests;

using System;
using System.Numerics;
using BladesOfTheDeccan.Core.Combat;
using Xunit;

public sealed class SiegeCombatPoolTests
{
    [Fact]
    public void TierACombatSharesTokensAndDoesNotAllocateDuringSteadyUpdates()
    {
        var tokens = new AttackTokenCoordinator(1);
        var pool = new SiegeCombatPool(tokens);
        var positions = new Vector3[SiegeCombatPool.Capacity];
        var active = new bool[SiegeCombatPool.Capacity];
        for (int index = 0; index < positions.Length; index++)
        {
            positions[index] = new Vector3(index % 2 == 0 ? -1.0f : 1.0f, 0.0f, 0.0f);
            active[index] = true;
        }

        for (int tick = 0; tick < 120; tick++)
        {
            pool.Update(1.0f / 60.0f, positions, active);
        }

        Assert.True(tokens.HolderCount <= 1);
        Assert.True(pool.GetSnapshot(0).MaxPosture > 0.0f);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int tick = 0; tick < 32; tick++)
        {
            pool.Update(1.0f / 60.0f, positions, active);
        }

        Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        pool.Reset();
        Assert.Equal(0, tokens.HolderCount);
    }

    [Fact]
    public void TierAWeaponAndGuardControlsApplyToEveryCombatant()
    {
        var pool = new SiegeCombatPool(new AttackTokenCoordinator(2));
        pool.SetWeaponLoadout(3);
        pool.SetStreamlinedGuard(true);
        for (int index = 0; index < SiegeCombatPool.Capacity; index++)
        {
            Assert.True(pool.GetSnapshot(index).StreamlinedGuard);
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => pool.SetWeaponLoadout(4));
    }
}
