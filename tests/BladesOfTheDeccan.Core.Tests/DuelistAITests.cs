namespace BladesOfTheDeccan.Core.Tests;

using System;
using System.Numerics;
using BladesOfTheDeccan.Core.Combat;
using BladesOfTheDeccan.Core.Contracts;
using Xunit;

public sealed class DuelistAITests
{
    [Fact]
    public void TokenCoordinatorExcludesSecondAttackerAndReleasesCleanly()
    {
        var tokens = new AttackTokenCoordinator();
        Assert.True(tokens.TryAcquire(11));
        Assert.True(tokens.TryAcquire(11));
        Assert.False(tokens.TryAcquire(22));
        Assert.Equal(1, tokens.HolderCount);
        Assert.True(tokens.IsHeldBy(11));

        tokens.Release(11);
        Assert.True(tokens.TryAcquire(22));
        tokens.Clear();
        Assert.Equal(0, tokens.HolderCount);
        Assert.False(tokens.IsHeldBy(22));
    }

    [Fact]
    public void AISpacesThenAttacksOnlyWithTokenOwnership()
    {
        AttackTokenCoordinator tokens = new();
        DuelistAI first = CreateAI(tokens);
        DuelistAI second = CreateAI(tokens);

        DuelistCommand spacing = first.Update(Input(distance: 3.0f));
        Assert.Equal(DuelistAction.Move, spacing.Action);
        Assert.Equal(-1.0f, spacing.MoveY);

        DuelistCommand attack = first.Update(Input(distance: 1.0f));
        Assert.Equal(DuelistAction.Attack, attack.Action);
        Assert.True(first.HasAttackToken);
        Assert.True(tokens.IsHeldBy(1));

        DuelistCommand waiting = second.Update(Input(id: 2, distance: 1.0f));
        Assert.NotEqual(DuelistAction.Attack, waiting.Action);
        Assert.Equal(1, tokens.HolderCount);
    }

    [Fact]
    public void AIReleasesTokenOnRecoveryAndPostureBreak()
    {
        AttackTokenCoordinator tokens = new();
        DuelistAI ai = CreateAI(tokens);
        _ = ai.Update(Input(distance: 1.0f));
        Assert.True(ai.HasAttackToken);

        DuelistCommand recovery = ai.Update(Input(selfPhase: CombatPhase.Recovery, distance: 1.0f));
        Assert.Equal(DuelistAction.None, recovery.Action);
        Assert.False(ai.HasAttackToken);
        Assert.Equal(0, tokens.HolderCount);

        _ = ai.Update(Input(distance: 1.0f, delta: 1.0f));
        DuelistCommand broken = ai.Update(Input(selfPhase: CombatPhase.PostureBroken, distance: 1.0f));
        Assert.Equal(DuelistAction.None, broken.Action);
        Assert.False(ai.HasAttackToken);
    }

    [Fact]
    public void AIRespondsToTheTelegraphedGuardDirection()
    {
        DuelistAI ai = CreateAI(new AttackTokenCoordinator());
        DuelistCommand command = ai.Update(Input(
            targetPhase: CombatPhase.Windup,
            targetDirection: CombatDirection.Right,
            distance: 1.5f
        ));

        Assert.Equal(DuelistAction.Block, command.Action);
        Assert.Equal(CombatDirection.Right, command.Direction);
        Assert.True(command.MoveIndex >= 0);
    }

    [Fact]
    public void StreamlinedAIParsParryOnceInsideTheThreatWindow()
    {
        DuelistAI ai = CreateAI(new AttackTokenCoordinator());
        DuelistCommand parry = ai.Update(Input(
            targetPhase: CombatPhase.Windup,
            targetDirection: CombatDirection.Right,
            distance: 1.5f,
            selfStreamlinedGuard: true,
            targetPhaseRemaining: 0.10f
        ));

        Assert.Equal(DuelistAction.Parry, parry.Action);
        DuelistCommand waiting = ai.Update(Input(
            targetPhase: CombatPhase.Windup,
            targetDirection: CombatDirection.Right,
            distance: 1.5f,
            selfStreamlinedGuard: true,
            targetPhaseRemaining: 0.10f
        ));
        Assert.Equal(DuelistAction.None, waiting.Action);
    }

    [Fact]
    public void MoveCycleIsDeterministicAndIncludesRedUnblockable()
    {
        AttackMoveContract[] attacks = CreateAttacks();
        DuelistAI first = new(attacks, CreateBlocks(), new AttackTokenCoordinator());
        DuelistAI second = new(attacks, CreateBlocks(), new AttackTokenCoordinator());
        CombatDirection[] firstDirections = new CombatDirection[attacks.Length];
        CombatDirection[] secondDirections = new CombatDirection[attacks.Length];

        for (int index = 0; index < attacks.Length; index++)
        {
            DuelistCommand firstCommand = first.Update(Input(distance: 1.0f, delta: 1.0f));
            DuelistCommand secondCommand = second.Update(Input(distance: 1.0f, delta: 1.0f));
            Assert.Equal(DuelistAction.Attack, firstCommand.Action);
            firstDirections[index] = firstCommand.Direction;
            secondDirections[index] = secondCommand.Direction;
        }

        Assert.Equal(firstDirections, secondDirections);
        Assert.Equal(CombatDirection.Left, firstDirections[0]);
        Assert.Equal(CombatDirection.Overhead, firstDirections[4]);
        Assert.False(attacks[4].IsBlockable);
        Assert.False(attacks[4].IsParryable);
    }

    [Fact]
    public void SteadyStateAIUpdatesHaveZeroManagedAllocations()
    {
        DuelistAI ai = CreateAI(new AttackTokenCoordinator());
        for (int index = 0; index < 512; index++)
        {
            _ = ai.Update(Input(distance: 1.0f + (index % 3) * 0.2f));
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int index = 0; index < 2048; index++)
        {
            _ = ai.Update(Input(distance: 1.0f + (index % 3) * 0.2f));
        }

        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(0L, allocated);
    }

    private static DuelistAI CreateAI(AttackTokenCoordinator tokens) => new(
        CreateAttacks(),
        CreateBlocks(),
        tokens,
        preferredRange: 1.0f,
        spacingRange: 2.0f,
        reactionSeconds: 0.10f,
        attackCooldownSeconds: 0.50f
    );

    private static DuelistAIInput Input(
        CombatPhase selfPhase = CombatPhase.Idle,
        CombatPhase targetPhase = CombatPhase.Idle,
        CombatDirection targetDirection = CombatDirection.None,
        float distance = 1.5f,
        ulong id = 1,
        float delta = 0.016f,
        bool selfStreamlinedGuard = false,
        float targetPhaseRemaining = 0.20f
    ) => new(
        id,
        Snapshot(selfPhase, streamlinedGuard: selfStreamlinedGuard),
        Snapshot(targetPhase, targetDirection, targetPhaseRemaining),
        new Vector2(0.0f, -1.0f),
        distance,
        delta,
        true
    );

    private static CombatSnapshot Snapshot(
        CombatPhase phase,
        CombatDirection direction = CombatDirection.None,
        float phaseRemaining = 0.20f,
        bool streamlinedGuard = false
    ) => new(
        phase,
        direction,
        phaseRemaining,
        100.0f,
        0.0f,
        100.0f,
        0.0f,
        phase == CombatPhase.Blocking,
        streamlinedGuard,
        0.0f
    );

    private static AttackMoveContract[] CreateAttacks()
    {
        return new[]
        {
            Move("left", CombatDirection.Left),
            Move("right", CombatDirection.Right),
            Move("overhead", CombatDirection.Overhead),
            Move("thrust", CombatDirection.Thrust),
            Move("red_overhead", CombatDirection.Overhead, false, false),
        };
    }

    private static AttackMoveContract[] CreateBlocks()
    {
        return new[]
        {
            Move("block_left", CombatDirection.Left) with { IsBlock = true },
            Move("block_right", CombatDirection.Right) with { IsBlock = true },
            Move("block_overhead", CombatDirection.Overhead) with { IsBlock = true },
            Move("block_thrust", CombatDirection.Thrust) with { IsBlock = true },
        };
    }

    private static AttackMoveContract Move(
        string id,
        CombatDirection direction,
        bool parryable = true,
        bool blockable = true
    ) => new AttackMoveContract(id, direction, 1.0f, 1.0f, parryable, blockable) with
    {
        WindupSeconds = 0.20f,
        ActiveSeconds = 0.12f,
        RecoverySeconds = 0.30f,
        HitstopSeconds = 0.08f,
    };
}
