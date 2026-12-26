namespace BladesOfTheDeccan.Game.Tests;

using System;
using BladesOfTheDeccan.Game.Rendering;
using BladesOfTheDeccan.Game.Wave3;
using Chickensoft.GoDotTest;
using Godot;

public sealed class Wave3FortSmokeTest : TestClass
{
    public Wave3FortSmokeTest(Node testScene)
        : base(testScene)
    {
    }

    [Test]
    public void Wave3FortContainsAllRoutesModulesAndControls()
    {
        Node? instance = InstantiateWave3();
        try
        {
            string[] requiredNodes =
            {
                "Terrain3DIntegration",
                "Gomukhi_Gate",
                "Tatbandi_Wall_Front_W1",
                "Charya_West_1",
                "Buruj_West_Back",
                "Chor_Darwaja_Postern",
                "Toffkhaana_Vault",
                "Basalt_Cave_Tunnel_1",
                "Route_Vertical_Start",
                "Route_Vertical_Rampart",
                "Route_Cave_Start",
                "Route_Cave_Postern",
                "Route_Frontal_Start",
                "Inner_Courtyard_Objective",
                "FortHud/FortHudRoot/ControlsReference",
                "GraphicsPresetController/GraphicsControls/GraphicsPresetSelector",
                "F3TelemetryOverlay",
            };
            foreach (string path in requiredNodes)
            {
                if (instance.GetNodeOrNull(path) is null)
                {
                    throw new InvalidOperationException($"Wave 3 scene is missing {path}.");
                }
            }

            if (instance is not Wave3FortController controller || FortRouteCatalog.Count != 3)
            {
                throw new InvalidOperationException("The Wave 3 route catalog or controller is missing.");
            }

            if (instance.GetNodeOrNull("FortHud") is not FortHud hud
                || !hud.ControlsText.Contains("MOUSE + KEYBOARD", StringComparison.Ordinal)
                || !hud.ControlsText.Contains("GAMEPAD", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("The cross-device controls reference is incomplete.");
            }

            if (instance.GetNodeOrNull("Terrain3DIntegration") is not Terrain3DAdapter terrain
                || terrain.UsesNativeTerrain && terrain.HoleSampleCount <= 0)
            {
                throw new InvalidOperationException("Terrain3D did not create its cave hole samples.");
            }
        }
        finally
        {
            instance.Free();
        }
    }

    [Test]
    public void Wave3RouteCheckpointsWeatherAndGraphicsAreDeterministic()
    {
        Node? instance = InstantiateWave3();
        try
        {
            if (instance is not Wave3FortController controller)
            {
                throw new InvalidOperationException("Wave 3 controller is missing.");
            }

            for (int route = 0; route < FortRouteCatalog.Count; route++)
            {
                controller.SelectRoute(route);
                if (controller.RouteIndex != route || controller.CheckpointIndex != 0)
                {
                    GD.PushError($"Route selection failed at {route}: index={controller.RouteIndex}, checkpoint={controller.CheckpointIndex}.");
                    throw new InvalidOperationException($"Route selection failed at {route}.");
                }

                int count = FortRouteCatalog.Get(route).Checkpoints.Length;
                controller.AdvanceCheckpoint();
                if (controller.CheckpointIndex != 1 % count)
                {
                    GD.PushError($"Checkpoint advance failed at {route}: count={count}, checkpoint={controller.CheckpointIndex}.");
                    throw new InvalidOperationException($"Checkpoint advance failed at {route}.");
                }

                controller.ResetRoute();
                if (controller.CheckpointIndex != 0 || controller.CombatActive)
                {
                    GD.PushError($"Route reset failed at {route}: checkpoint={controller.CheckpointIndex}, combat={controller.CombatActive}.");
                    throw new InvalidOperationException($"Route reset failed at {route}.");
                }
            }

            controller.ToggleMonsoon();
            if (controller.MonsoonEnabled)
            {
                GD.PushError($"Monsoon toggle did not change the preset: enabled={controller.MonsoonEnabled}.");
                throw new InvalidOperationException("Monsoon toggle did not change the preset.");
            }

            controller.ToggleMonsoon();
            if (instance.GetNodeOrNull("GraphicsPresetController") is not GraphicsPresetController graphics)
            {
                GD.PushError("Graphics preset controller is missing.");
                throw new InvalidOperationException("Graphics preset controller is missing.");
            }

            graphics.SetQuality(GraphicsQuality.Ultra);
            if (graphics.AppliedQuality != GraphicsQuality.Ultra)
            {
                GD.PushError($"Ultra graphics selection was not preserved: applied={graphics.AppliedQuality}, selected={graphics.Quality}.");
                throw new InvalidOperationException("Ultra graphics selection was not preserved.");
            }
        }
        finally
        {
            instance.Free();
        }
    }

    [Test]
    public void Wave3StealthActionsAndCombatHandoffAreLifecycleSafe()
    {
        Node? instance = InstantiateWave3();
        try
        {
            if (instance is not Wave3FortController controller
                || instance.GetNodeOrNull<Node3D>("PlayerBlockout") is not Node3D player
                || instance.GetNodeOrNull<Node3D>("StealthGuard1") is not Node3D guard
                || instance.GetNodeOrNull("StealthLighting") is not StealthLightingController lighting)
            {
                throw new InvalidOperationException("Wave 3 stealth actors are missing.");
            }

            controller.SelectRoute(2);
            Vector3 forward = -guard.GlobalTransform.Basis.Z;
            player.GlobalPosition = guard.GlobalPosition - forward;
            if (!controller.TryNearestTakedown() || controller.TakedownCount != 1)
            {
                throw new InvalidOperationException("A behind-target Wagh Nakh takedown did not resolve.");
            }

            controller.ResetRoute();
            int lightCount = lighting.Registry.Count;
            controller.ToggleNearestMashal();
            if (controller.MashalLit || lighting.Registry.Count != lightCount - 1)
            {
                throw new InvalidOperationException("Mashal extinction did not update LightRegistry.");
            }

            controller.ToggleNearestMashal();
            if (!controller.MashalLit || lighting.Registry.Count != lightCount)
            {
                throw new InvalidOperationException("Mashal re-lighting did not restore LightRegistry.");
            }

            controller.BeginCombat();
            if (!controller.CombatActive)
            {
                throw new InvalidOperationException("Combat did not take ownership of the shared player.");
            }

            controller.ResetRoute();
            if (controller.CombatActive)
            {
                throw new InvalidOperationException("Route reset did not leave combat mode.");
            }
        }
        finally
        {
            instance.Free();
        }
    }

    [Test]
    public void Wave3SceneTeardownLeavesNoOrphanNodes()
    {
        long before = (long)Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount);
        Node? instance = InstantiateWave3();
        instance.Free();
        long after = (long)Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount);
        if (after != before)
        {
            throw new InvalidOperationException($"Wave 3 teardown changed orphan count from {before} to {after}.");
        }
    }

    private Node InstantiateWave3()
    {
        PackedScene? scene = GD.Load<PackedScene>("res://Wave3Fort.tscn");
        if (scene is null)
        {
            throw new InvalidOperationException("Unable to load res://Wave3Fort.tscn.");
        }

        Node? instance = scene.Instantiate();
        if (instance is null)
        {
            throw new InvalidOperationException("Unable to instantiate res://Wave3Fort.tscn.");
        }

        TestScene.AddChild(instance);
        return instance;
    }
}
