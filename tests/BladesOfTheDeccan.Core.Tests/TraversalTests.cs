namespace BladesOfTheDeccan.Core.Tests;

using System;
using System.Numerics;
using BladesOfTheDeccan.Core.Stealth;
using BladesOfTheDeccan.Core.Traversal;
using Xunit;

public sealed class TraversalTests
{
    [Fact]
    public void RopeCliffAndLedgeTransitionsAreDeterministic()
    {
        var traversal = new TraversalStateMachine();
        var rope = new RopeAnchorContract(4, new Vector3(0.0f, 2.0f, 0.0f), 3.0f, 1.0f);
        Assert.True(traversal.BeginRopeClimb(rope, Vector3.Zero));
        Assert.Equal(VerticalTraversalState.RopeClimbing, traversal.State);
        Assert.False(traversal.BeginRopeClimb(rope, Vector3.Zero));

        var ledge = new LedgeContract(8, new Vector3(0.0f, 2.0f, -1.0f), Vector3.Negate(Vector3.UnitZ), 3.0f, 0.5f);
        Assert.True(traversal.BeginLedgeMantle(ledge, new Vector3(0.0f, 2.0f, 0.0f)));
        Assert.Equal(VerticalTraversalState.LedgeMantle, traversal.State);
        Assert.Equal(VerticalTraversalState.Grounded, traversal.Tick(1.0f));
        Assert.Equal(-1, traversal.ActiveAnchorId);

        var cliff = new CliffAnchorContract(9, new Vector3(1.0f, 0.0f, 0.0f), Vector3.UnitX, 2.0f);
        Assert.True(traversal.BeginCliffClimb(cliff, Vector3.Zero));
        traversal.Cancel();
        Assert.Equal(VerticalTraversalState.Grounded, traversal.State);
    }

    [Fact]
    public void GroundedMantleAndElevatedTakedownAreSupported()
    {
        var traversal = new TraversalStateMachine();
        var ledge = new LedgeContract(12, new Vector3(0.0f, 1.0f, -1.0f), Vector3.Negate(Vector3.UnitZ), 2.0f, 0.5f);
        Assert.True(traversal.BeginGroundedMantle(ledge, Vector3.Zero));
        Assert.Equal(VerticalTraversalState.LedgeMantle, traversal.State);
        Assert.Equal(VerticalTraversalState.Grounded, traversal.Tick(0.5f));

        var takedowns = new WaghNakhSystem();
        WaghNakhEligibility elevated = takedowns.Evaluate(
            12,
            new Vector3(0.0f, 2.0f, 0.0f),
            Vector3.Zero,
            Vector3.Negate(Vector3.UnitZ),
            GuardPerceptionState.Suspicious,
            2.4f,
            true
        );
        Assert.True(elevated.IsEligible);
    }

    [Fact]
    public void TraversalRejectsOutOfReachAndInvalidTransitions()
    {
        var traversal = new TraversalStateMachine();
        var rope = new RopeAnchorContract(1, new Vector3(10.0f, 0.0f, 0.0f));
        Assert.Throws<ArgumentException>(() => traversal.BeginRopeClimb(rope, Vector3.Zero));
        Assert.Equal(VerticalTraversalState.Grounded, traversal.State);
        Assert.False(traversal.BeginLedgeMantle(
            new LedgeContract(2, Vector3.Zero, Vector3.Negate(Vector3.UnitZ)),
            Vector3.Zero
        ));
    }

    [Fact]
    public void MashalTogglesAndExtinguishes()
    {
        var mashal = new MashalStateMachine();
        Assert.False(mashal.IsLit);
        Assert.True(mashal.Toggle());
        Assert.Equal(MashalState.Lit, mashal.State);
        Assert.False(mashal.Toggle());
        mashal.Light();
        mashal.Extinguish();
        Assert.Equal(MashalState.Extinguished, mashal.State);
    }

    [Fact]
    public void WaghNakhRequiresBehindNonAlertedTargetInReach()
    {
        var system = new WaghNakhSystem();
        WaghNakhEligibility eligible = system.Evaluate(
            5,
            new Vector3(0.0f, 0.0f, 1.0f),
            Vector3.Zero,
            Vector3.Negate(Vector3.UnitZ),
            GuardPerceptionState.Unaware
        );
        Assert.True(eligible.IsEligible);

        Assert.Equal(
            WaghNakhFailureReason.TargetFacing,
            system.Evaluate(5, Vector3.Zero, Vector3.Zero, Vector3.Negate(Vector3.UnitZ), GuardPerceptionState.Suspicious).Reason
        );
        Assert.Equal(
            WaghNakhFailureReason.AlertedTarget,
            system.Evaluate(5, new Vector3(0.0f, 0.0f, 1.0f), Vector3.Zero, Vector3.Negate(Vector3.UnitZ), GuardPerceptionState.Alerted).Reason
        );
        Assert.Equal(
            WaghNakhFailureReason.TooFar,
            system.Evaluate(5, new Vector3(0.0f, 0.0f, 4.0f), Vector3.Zero, Vector3.Negate(Vector3.UnitZ), GuardPerceptionState.Unaware).Reason
        );

        WaghNakhResolution resolution = system.TryResolve(
            5,
            new Vector3(0.0f, 0.0f, 1.0f),
            Vector3.Zero,
            Vector3.Negate(Vector3.UnitZ),
            GuardPerceptionState.Suspicious
        );
        Assert.True(resolution.Resolved);
        Assert.Equal(5, resolution.TargetId);
    }

    [Fact]
    public void TraversalAndTakedownHotPathsDoNotAllocate()
    {
        var traversal = new TraversalStateMachine();
        var rope = new RopeAnchorContract(1, new Vector3(0.0f, 1.0f, 0.0f), 2.0f, 100.0f);
        Assert.True(traversal.BeginRopeClimb(rope, Vector3.Zero));
        var takedowns = new WaghNakhSystem();
        _ = takedowns.Evaluate(2, new Vector3(0.0f, 0.0f, 1.0f), Vector3.Zero, Vector3.Negate(Vector3.UnitZ), GuardPerceptionState.Unaware);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int iteration = 0; iteration < 128; iteration++)
        {
            _ = traversal.Tick(0.001f);
            _ = takedowns.Evaluate(2, new Vector3(0.0f, 0.0f, 1.0f), Vector3.Zero, Vector3.Negate(Vector3.UnitZ), GuardPerceptionState.Unaware);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
