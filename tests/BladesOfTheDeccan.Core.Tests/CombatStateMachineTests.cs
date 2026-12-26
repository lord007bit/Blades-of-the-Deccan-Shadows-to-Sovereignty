namespace BladesOfTheDeccan.Core.Tests;

using System.Numerics;
using BladesOfTheDeccan.Core.Combat;
using BladesOfTheDeccan.Core.Contracts;
using BladesOfTheDeccan.Core.Events;
using BladesOfTheDeccan.Core.Mounting;
using Xunit;

public sealed class CombatStateMachineTests
{
    [Fact]
    public void AttackPhasesHitstopAndHitDeduplicationAreDeterministic()
    {
        var machine = new CombatStateMachine(TestWeapon());
        AttackMoveContract move = TestMove(CombatDirection.Left);

        Assert.True(machine.TryAttack(move));
        Assert.Equal(CombatPhase.Windup, machine.Snapshot.Phase);
        machine.Tick(0.10f);
        Assert.Equal(CombatPhase.Active, machine.Snapshot.Phase);

        CombatHitResult hit = machine.TryResolveOutgoingHit(42, 0.50f);
        Assert.Equal(CombatOutcome.Hit, hit.Outcome);
        Assert.Equal(42UL, hit.TargetId);
        Assert.True(hit.Damage > 0.0f);
        Assert.Equal(CombatPhase.Hitstop, machine.Snapshot.Phase);

        machine.Tick(0.08f);
        Assert.Equal(CombatPhase.Active, machine.Snapshot.Phase);
        Assert.Equal(CombatOutcome.Ignored, machine.TryResolveOutgoingHit(42, 0.50f).Outcome);
        machine.Tick(0.20f);
        Assert.Equal(CombatPhase.Recovery, machine.Snapshot.Phase);
        machine.Tick(0.30f);
        Assert.Equal(CombatPhase.Idle, machine.Snapshot.Phase);
    }

    [Theory]
    [InlineData(CombatDirection.Left)]
    [InlineData(CombatDirection.Right)]
    [InlineData(CombatDirection.Overhead)]
    [InlineData(CombatDirection.Thrust)]
    public void EveryDirectionSupportsMatchingBlockAndRejectsWrongGuard(CombatDirection direction)
    {
        var machine = new CombatStateMachine(TestWeapon());
        AttackMoveContract move = TestMove(direction);
        machine.SetBlock(direction, true);

        CombatResolution blocked = machine.ResolveIncomingAttack(move, 20.0f, 10.0f);
        Assert.Equal(CombatOutcome.Blocked, blocked.Outcome);
        Assert.True(blocked.HealthDamage < 20.0f);

        var wrongGuard = new CombatStateMachine(TestWeapon());
        CombatDirection wrong = direction == CombatDirection.Left
            ? CombatDirection.Right
            : CombatDirection.Left;
        wrongGuard.SetBlock(wrong, true);
        Assert.Equal(CombatOutcome.Hit, wrongGuard.ResolveIncomingAttack(move, 20.0f, 10.0f).Outcome);
    }

    [Fact]
    public void FootworkMomentumScalesDamageAndPosture()
    {
        var stationary = new CombatStateMachine(TestWeapon());
        var moving = new CombatStateMachine(TestWeapon());
        moving.SetMovement(Vector2.UnitX, 0.35f);
        Assert.Equal(1.0f, moving.Momentum, 3);

        Assert.True(stationary.TryAttack(TestMove(CombatDirection.Right)));
        Assert.True(moving.TryAttack(TestMove(CombatDirection.Right)));
        stationary.Tick(0.10f);
        moving.Tick(0.10f);

        CombatHitResult baseHit = stationary.TryResolveOutgoingHit(1, 0.50f);
        CombatHitResult momentumHit = moving.TryResolveOutgoingHit(1, 0.50f);
        Assert.True(momentumHit.Damage > baseHit.Damage);
        Assert.True(momentumHit.PostureDamage > baseHit.PostureDamage);
    }

    [Fact]
    public void StreamlinedGuardUsesTimingParryInsteadOfDirectionalBlock()
    {
        var machine = new CombatStateMachine(TestWeapon());
        AttackMoveContract gold = TestMove(CombatDirection.Overhead);
        machine.SetStreamlinedGuard(true);
        machine.SetBlock(CombatDirection.Overhead, true);

        Assert.Equal(CombatOutcome.Hit, machine.ResolveIncomingAttack(gold, 20.0f, 10.0f).Outcome);
        machine.Tick(0.08f);
        Assert.True(machine.TryParry());
        CombatResolution parried = machine.ResolveIncomingAttack(gold, 20.0f, 10.0f);
        Assert.Equal(CombatOutcome.Parried, parried.Outcome);
        Assert.Equal(0.0f, parried.HealthDamage);
        Assert.True(parried.AttackerPostureDamage > 0.0f);
        Assert.Equal(CombatPhase.Hitstop, machine.Snapshot.Phase);
    }

    [Fact]
    public void ReflectedPostureCanBreakTheAttackerAfterParry()
    {
        var machine = new CombatStateMachine(TestWeapon());
        machine.ApplyPostureDamage(60.0f);
        machine.ApplyPostureDamage(60.0f);

        Assert.Equal(100.0f, machine.Posture);
        Assert.Equal(CombatPhase.Hitstop, machine.Snapshot.Phase);
        machine.Tick(0.08f);
        Assert.Equal(CombatPhase.PostureBroken, machine.Snapshot.Phase);
        machine.Tick(1.50f);
        Assert.Equal(CombatPhase.Idle, machine.Snapshot.Phase);
        Assert.Equal(0.0f, machine.Posture);
    }

    [Fact]
    public void TelegraphedGoldAndRedMovesHaveDistinctDefensiveRules()
    {
        var machine = new CombatStateMachine(TestWeapon());
        AttackMoveContract gold = TestMove(CombatDirection.Left);
        AttackMoveContract red = TestMove(CombatDirection.Thrust) with
        {
            IsParryable = false,
            IsBlockable = false,
        };

        Assert.Equal(TelegraphKind.GoldParryable, CombatStateMachine.GetTelegraph(gold).Kind);
        Assert.Equal(TelegraphKind.RedUnblockable, CombatStateMachine.GetTelegraph(red).Kind);
        machine.SetBlock(CombatDirection.Thrust, true);
        Assert.True(machine.TryParry());
        CombatResolution resolution = machine.ResolveIncomingAttack(red, 20.0f, 10.0f);
        Assert.Equal(CombatOutcome.Unblockable, resolution.Outcome);
        Assert.Equal(20.0f, resolution.HealthDamage);
    }

    [Fact]
    public void PostureBreakExposesDefenderAndThenRecovers()
    {
        CombatTuning tuning = CombatTuning.Default with { MaxPosture = 20.0f };
        var machine = new CombatStateMachine(TestWeapon(), tuning);
        AttackMoveContract move = TestMove(CombatDirection.Left);
        machine.SetBlock(CombatDirection.Left, true);

        Assert.Equal(CombatOutcome.Blocked, machine.ResolveIncomingAttack(move, 20.0f, 10.0f).Outcome);
        machine.Tick(0.03f);
        CombatResolution broken = machine.ResolveIncomingAttack(move, 20.0f, 10.0f);
        Assert.Equal(CombatOutcome.PostureBreak, broken.Outcome);
        machine.Tick(0.08f);
        Assert.Equal(CombatPhase.PostureBroken, machine.Snapshot.Phase);
        machine.Tick(1.50f);
        Assert.Equal(CombatPhase.Idle, machine.Snapshot.Phase);
        Assert.Equal(0.0f, machine.Posture);
    }

    [Fact]
    public void MountSeamScalesFootworkWithoutEngineDependency()
    {
        var mount = new TestMount();
        var machine = new CombatStateMachine(TestWeapon(), mount: mount);
        mount.SetMounted(true);
        machine.SetMovement(new Vector2(0.5f, 0.0f), 0.35f);

        Assert.Same(mount, machine.MountController);
        Assert.Equal(1.0f, machine.Momentum, 3);
    }

    [Fact]
    public void CoreEventsCarryCombatDetails()
    {
        var bus = new CoreEventBus();
        CombatEvent? received = null;
        void Handler(CombatEvent value) => received = value;
        bus.Subscribe<CombatEvent>(Handler);
        var machine = new CombatStateMachine(TestWeapon(), events: bus);

        Assert.True(machine.TryAttack(TestMove(CombatDirection.Right)));
        Assert.Equal(CombatEventType.AttackStarted, received?.Type);
        Assert.Equal(CombatDirection.Right, received?.Direction);
        bus.Unsubscribe<CombatEvent>(Handler);
    }

    private static WeaponContract TestWeapon() => new(
        "test_weapon",
        20.0f,
        1.0f,
        0.10f,
        0.20f,
        0.30f,
        10.0f
    );

    private static AttackMoveContract TestMove(CombatDirection direction) => new AttackMoveContract(
        $"test_{direction}",
        direction,
        1.0f,
        1.0f,
        true,
        true
    ) with
    {
        WindupSeconds = 0.10f,
        ActiveSeconds = 0.20f,
        RecoverySeconds = 0.30f,
        HitstopSeconds = 0.08f,
    };

    private sealed class TestMount : IMountController
    {
        public bool IsMounted { get; private set; }

        public void SetMounted(bool mounted) => IsMounted = mounted;

        public float GetLocomotionMultiplier() => IsMounted ? 2.0f : 1.0f;
    }
}
