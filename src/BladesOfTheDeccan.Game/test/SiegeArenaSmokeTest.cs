namespace BladesOfTheDeccan.Game.Tests;

using System;
using System.Threading.Tasks;
using BladesOfTheDeccan.Core.Crowd;
using BladesOfTheDeccan.Game.UI;
using BladesOfTheDeccan.Game.Wave4;
using Chickensoft.GoDotTest;
using Godot;

public sealed class SiegeArenaSmokeTest : TestClass
{
    public SiegeArenaSmokeTest(Node testScene)
        : base(testScene)
    {
    }

    [Test]
    public async Task SiegeArenaSupports120And180FightersWithoutNodeGrowth()
    {
        long orphansBefore = (long)Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount);
        Node? instance = InstantiateSiege();
        try
        {
            if (instance is not SiegeArenaController arena)
            {
                throw new InvalidOperationException("The siege scene did not create its controller.");
            }

            int childCount = instance.GetChildCount();
            AssertCrowd(arena.CrowdSnapshot, 120);
            arena.SetPreset180();
            AssertCrowd(arena.CrowdSnapshot, 180);
            if (instance.GetChildCount() != childCount)
            {
                throw new InvalidOperationException("A stress preset allocated scene nodes.");
            }

            arena.ToggleTierDebug();
            if (!arena.TierDebugVisible)
            {
                throw new InvalidOperationException("Tier bounds did not toggle on.");
            }

            arena.ToggleTierDebug();
            arena.SetPreset120();
            AssertCrowd(arena.CrowdSnapshot, 120);
            if (arena.ActiveTokenCount != 0)
            {
                throw new InvalidOperationException("Siege reset retained attack tokens.");
            }

            arena._PhysicsProcess(0.016);
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.ProcessFrame);
            VerifyHudAndTelemetry(instance);
        }
        finally
        {
            instance?.Free();
        }

        long orphansAfter = (long)Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount);
        if (orphansAfter != orphansBefore)
        {
            throw new InvalidOperationException(
                $"Siege teardown changed orphan count from {orphansBefore} to {orphansAfter}."
            );
        }
    }

    [Test]
    public async Task SiegeArenaPhysicsHasZeroManagedAllocationAfterWarmup()
    {
        Node? instance = InstantiateSiege();
        try
        {
            if (instance is not SiegeArenaController arena)
            {
                throw new InvalidOperationException("The siege scene did not create its controller.");
            }

            for (int index = 0; index < 4; index++)
            {
                arena._PhysicsProcess(0.016);
                await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.ProcessFrame);
            }

            for (int index = 0; index < 4; index++)
            {
                arena._PhysicsProcess(0.016);
                AssertZeroArenaPhysics(arena);
                await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.ProcessFrame);
            }
        }
        finally
        {
            instance?.Free();
        }
    }

    private static void AssertZeroArenaPhysics(SiegeArenaController arena)
    {
        if (arena.LastPhysicsAllocatedBytes != 0)
        {
            Console.Error.WriteLine($"::error::Arena physics allocated {arena.LastPhysicsAllocatedBytes} B in a steady-state callback.");
            throw new InvalidOperationException(
                $"Arena physics allocated {arena.LastPhysicsAllocatedBytes} B in a steady-state callback."
            );
        }
    }

    private static void VerifyHudAndTelemetry(Node instance)
    {
        if (instance.GetNodeOrNull("SiegeHud") is not SiegeHud hud
            || !hud.ControlsText.Contains("Volley", StringComparison.Ordinal)
            || !hud.StatusText.Contains("TIERS", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The siege HUD surfaces are incomplete.");
        }

        if (instance.GetNodeOrNull("F3TelemetryOverlay") is not F3TelemetryOverlay telemetry)
        {
            throw new InvalidOperationException("Release F3 telemetry is missing from the siege scene.");
        }

        hud._Process(0.2);
        telemetry.Visible = true;
        telemetry._Process(0.3);
        if (!telemetry.TelemetryText.Contains("Tier A promotions/demotions:", StringComparison.Ordinal)
            || !telemetry.TelemetryText.Contains("GC allocated B/frame:", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Wave 4B telemetry counters are missing.");
        }
    }

    private Node InstantiateSiege()
    {
        PackedScene scene = GD.Load<PackedScene>("res://SiegeArena.tscn")
            ?? throw new InvalidOperationException("Unable to load res://SiegeArena.tscn.");
        Node? instance = scene.Instantiate();
        if (instance is null)
        {
            throw new InvalidOperationException("Unable to instantiate the siege scene.");
        }

        TestScene.AddChild(instance);
        return instance;
    }

    private static void AssertCrowd(CrowdSnapshot snapshot, int expectedActive)
    {
        int active = snapshot.TierACount + snapshot.TierBCount + snapshot.TierCCount;
        if (active != expectedActive || snapshot.TierACount > ConcentricCrowdEngine.TierALimit
            || snapshot.TierBCount < 40 || snapshot.TierBCount > 80)
        {
            throw new InvalidOperationException(
                $"Unexpected siege tiers A={snapshot.TierACount}, B={snapshot.TierBCount}, C={snapshot.TierCCount}; active={active}."
            );
        }
    }
}
