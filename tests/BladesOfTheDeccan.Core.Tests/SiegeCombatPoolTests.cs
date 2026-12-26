namespace BladesOfTheDeccan.Core.Tests;

using System;
using System.Numerics;
using BladesOfTheDeccan.Core.Combat;
using BladesOfTheDeccan.Core.Contracts;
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
    public void TierACombatResolvesDamageAndPreservesOtherTokenOwnersOnReset()
    {
        var tokens = new AttackTokenCoordinator(2);
        var pool = new SiegeCombatPool(tokens);
        var positions = new Vector3[SiegeCombatPool.Capacity];
        var active = new bool[SiegeCombatPool.Capacity];
        positions[0] = new Vector3(-0.5f, 0.0f, 0.0f);
        positions[1] = new Vector3(0.5f, 0.0f, 0.0f);
        active[0] = true;
        active[1] = true;
        pool.Update(1.0f / 60.0f, positions, active);
        Assert.True(tokens.TryAcquire(42));

        bool tookDamage = false;
        for (int tick = 0; tick < 120; tick++)
        {
            pool.Update(1.0f / 60.0f, positions, active);
            tookDamage |= pool.GetSnapshot(0).Health < 100.0f
                || pool.GetSnapshot(1).Health < 100.0f;
        }

        Assert.True(tookDamage, "Tier A attacks did not resolve any incoming damage.");
        pool.Reset();
        Assert.Equal(1, tokens.HolderCount);
        Assert.True(tokens.IsHeldBy(42));
    }

    [Fact]
    public void TierAFighterHandoffBindsPromotedSlotsWithoutAllocating()
    {
        var pool = new SiegeCombatPool(new AttackTokenCoordinator(1));
        var positions = new Vector3[40];
        var active = new bool[40];
        positions[0] = new Vector3(-1.0f, 0.0f, 0.0f);
        positions[1] = new Vector3(1.0f, 0.0f, 0.0f);
        positions[20] = positions[0];
        positions[21] = positions[1];
        active[0] = true;
        active[1] = true;
        pool.Update(1.0f / 60.0f, positions, active);
        Assert.True(pool.TryGetFighterPose(0, out _, out _, out _));

        active[0] = false;
        active[1] = false;
        active[20] = true;
        active[21] = true;
        long before = GC.GetAllocatedBytesForCurrentThread();
        pool.Update(1.0f / 60.0f, positions, active);
        Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.False(pool.TryGetFighterPose(0, out _, out _, out _));
        Assert.True(pool.TryGetFighterPose(20, out _, out _, out _));
        Assert.True(pool.TryGetFighterPose(21, out _, out _, out _));
    }

    [Fact]
    public void TierALoadoutUsesSuppliedWeaponAndMoveContracts()
    {
        var pool = new SiegeCombatPool(new AttackTokenCoordinator(1));
        var weapon = new WeaponContract("test_weapon", 37.0f, 2.0f, 0.01f, 0.10f, 0.30f, 5.0f);
        var attack = new AttackMoveContract("test_red", CombatDirection.Left, 1.0f, 1.0f, false, false)
        {
            WindupSeconds = 0.01f,
            ActiveSeconds = 0.10f,
            RecoverySeconds = 0.30f,
            HitstopSeconds = 0.01f,
        };
        var block = new AttackMoveContract("test_block", CombatDirection.Left, 1.0f, 1.0f, true, true)
        {
            IsBlock = true,
        };
        var attacks = new[] { attack, attack, attack, attack };
        var blocks = new[] { block, block, block, block };
        pool.SetWeaponLoadout(0, weapon, attacks, blocks);
        var positions = new Vector3[SiegeCombatPool.Capacity];
        var active = new bool[SiegeCombatPool.Capacity];
        positions[0] = new Vector3(-0.5f, 0.0f, 0.0f);
        positions[1] = new Vector3(0.5f, 0.0f, 0.0f);
        active[0] = true;
        active[1] = true;

        pool.Update(0.016f, positions, active);

        Assert.Equal(63.0f, pool.GetSnapshot(1).Health, 3);
    }

    [Fact]
    public void TierAParryReflectsPostureWithoutHealthDamage()
    {
        var pool = new SiegeCombatPool(new AttackTokenCoordinator(1));
        pool.SetStreamlinedGuard(true);
        var weapon = new WeaponContract("test_weapon", 20.0f, 2.0f, 0.01f, 0.10f, 0.30f, 10.0f)
        {
            ParryWindowSeconds = 0.20f,
        };
        var attack = new AttackMoveContract("test_gold", CombatDirection.Left, 1.0f, 1.0f, true, true)
        {
            WindupSeconds = 0.01f,
            ActiveSeconds = 0.10f,
            RecoverySeconds = 0.30f,
            HitstopSeconds = 0.01f,
        };
        var block = new AttackMoveContract("test_block", CombatDirection.Left, 1.0f, 1.0f, true, true)
        {
            IsBlock = true,
        };
        var attacks = new[] { attack, attack, attack, attack };
        var blocks = new[] { block, block, block, block };
        pool.SetWeaponLoadout(0, weapon, attacks, blocks);
        var positions = new Vector3[SiegeCombatPool.Capacity];
        var active = new bool[SiegeCombatPool.Capacity];
        positions[0] = new Vector3(-0.5f, 0.0f, 0.0f);
        positions[1] = new Vector3(0.5f, 0.0f, 0.0f);
        active[0] = true;
        active[1] = true;

        pool.Update(0.016f, positions, active);

        Assert.Equal(100.0f, pool.GetSnapshot(1).Health);
        Assert.Equal(15.0f, pool.GetSnapshot(0).Posture, 3);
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
