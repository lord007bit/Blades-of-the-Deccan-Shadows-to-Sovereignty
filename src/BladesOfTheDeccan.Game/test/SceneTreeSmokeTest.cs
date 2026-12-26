namespace BladesOfTheDeccan.Game.Tests;

using System;
using BladesOfTheDeccan.Core.Combat;
using BladesOfTheDeccan.Core.Contracts;
using BladesOfTheDeccan.Game.Combat;
using BladesOfTheDeccan.Game.Rendering;
using BladesOfTheDeccan.Game.UI;
using Chickensoft.GoDotTest;
using Godot;

public sealed class SceneTreeSmokeTest : TestClass
{
    public SceneTreeSmokeTest(Node testScene)
        : base(testScene)
    {
    }

    [Test]
    public void GreyboxMainSceneBootsProceduralNodes()
    {
        Node? instance = InstantiateGreybox();
        try
        {
            string[] requiredNodes =
            {
                "Ground",
                "PlayerBlockout",
                "PlayerBlockout/WeaponBlockout",
                "EnemyBlockout1",
                "GroundCollision",
                "SparringCourtyardController/CombatInputController",
                "SparringCourtyardController/CombatCameraController",
                "SparringCourtyardController/CombatUi/RemapGamepadAttack",
                "Wave1A_Blockout",
                "GreyboxCamera",
                "GreyboxSun",
                "WorldEnvironment",
                "GreyboxUi/MarathiLabel",
                "GraphicsPresetController/GraphicsControls/GraphicsPresetSelector",
                "GraphicsPresetController/GraphicsControls/QuitButton",
                "F3TelemetryOverlay",
            };
            foreach (string nodeName in requiredNodes)
            {
                if (instance.GetNodeOrNull(nodeName) is null)
                {
                    throw new InvalidOperationException(
                        $"Greybox scene is missing {nodeName}."
                    );
                }
            }

            if (instance.GetNodeOrNull("Ground") is not MeshInstance3D ground
                || ground.MaterialOverride is not StandardMaterial3D floorMaterial
                || floorMaterial.AlbedoTexture is null)
            {
                throw new InvalidOperationException("The basalt floor material was not applied.");
            }

            if (instance.GetNodeOrNull("WorldEnvironment") is not WorldEnvironment worldEnvironment
                || worldEnvironment.Environment?.Sky?.SkyMaterial is not PanoramaSkyMaterial panorama
                || panorama.Panorama is null)
            {
                throw new InvalidOperationException("The HDRI panorama was not applied.");
            }

            if (instance.GetNodeOrNull("GreyboxUi/MarathiLabel") is not Label marathiLabel
                || marathiLabel.Text.Length == 0
                || marathiLabel.GetThemeFont("font") is null)
            {
                throw new InvalidOperationException("The Marathi font label was not configured.");
            }
        }
        finally
        {
            instance.Free();
        }
    }

    [Test]
    public void PresetsAndReleaseTelemetryAreSmokeTestable()
    {
        Node? instance = InstantiateGreybox();
        try
        {
            if (instance.GetNodeOrNull("GraphicsPresetController") is not GraphicsPresetController controller)
            {
                throw new InvalidOperationException("Graphics preset controller is missing.");
            }
            controller.SetQuality(GraphicsQuality.Ultra);
            if (controller.AppliedQuality != GraphicsQuality.Ultra)
            {
                throw new InvalidOperationException("Ultra preset was not applied.");
            }

            if (instance.GetNodeOrNull("F3TelemetryOverlay") is not F3TelemetryOverlay telemetry)
            {
                throw new InvalidOperationException("F3 telemetry overlay is missing.");
            }
            telemetry.Visible = true;
            telemetry._Process(0.3);
            string[] requiredText =
            {
                "FPS:",
                "Frame ms:",
                "Draw calls:",
                "Rendered objects:",
                "Rendered primitives:",
                "VRAM MB:",
                "GC allocated B/update:",
                "Managed heap MB:",
            };
            foreach (string text in requiredText)
            {
                if (!telemetry.TelemetryText.Contains(text, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException($"Telemetry is missing {text}.");
                }
            }
        }
        finally
        {
            instance.Free();
        }
    }

    [Test]
    public void Wave2BRigAndHudNodesArePresent()
    {
        Node? instance = InstantiateGreybox();
        try
        {
            string[] requiredNodes =
            {
                "PlayerBlockout/Rig/AnimationPlayer",
                "PlayerBlockout/Rig/AnimationTree",
                "PlayerBlockout/Rig/Skeleton/TwoBoneIK",
                "PlayerBlockout/Rig/Skeleton/WeaponSocket/WeaponTip",
                "PlayerBlockout/Rig/SlashTrail",
                "EnemyBlockout1/Rig/AnimationTree",
                "EnemyBlockout1/Rig/SlashTrail",
                "SparringCourtyardController/CombatUi/CombatHud",
                "Wave2WeaponRack",
                "Wave2CourtyardProps",
            };
            foreach (string nodeName in requiredNodes)
            {
                if (instance.GetNodeOrNull(nodeName) is null)
                {
                    throw new InvalidOperationException($"Wave 2B scene is missing {nodeName}.");
                }
            }
        }
        finally
        {
            instance.Free();
        }
    }

    [Test]
    public void Wave2BAttackVisualTransitionIsSmokeTestable()
    {
        Node? instance = InstantiateGreybox();
        try
        {
            if (instance.GetNodeOrNull("PlayerBlockout/Rig") is not ProceduralHumanoidRig rig)
            {
                throw new InvalidOperationException("Wave 2B procedural rig is missing.");
            }

            CombatSnapshot windup = new(
                CombatPhase.Windup,
                CombatDirection.Left,
                0.20f,
                100.0f,
                0.0f,
                100.0f,
                0.0f,
                false,
                false,
                0.0f
            );
            rig.SetAttackVisual(windup, true);
            rig.SetAttackVisual(windup with { Phase = CombatPhase.Active }, true);
            rig.ResetPose();
        }
        finally
        {
            instance.Free();
        }
    }

    [Test]
    public void Wave2BWeaponAndTargetControlsAreDeterministic()
    {
        Node? instance = InstantiateGreybox();
        try
        {
            if (instance.GetNodeOrNull("SparringCourtyardController") is not SparringCourtyardController courtyard)
            {
                throw new InvalidOperationException("Wave 2B courtyard controller is missing.");
            }

            for (int weapon = 0; weapon < 4; weapon++)
            {
                courtyard.SelectWeapon(weapon);
                if (courtyard.WeaponIndex != weapon || courtyard.PlayerSnapshot.Health <= 0.0f)
                {
                    throw new InvalidOperationException($"Weapon selection failed at {weapon}.");
                }
            }

            courtyard.SetEncounterMode(3);
            courtyard.CycleTarget();
            if (courtyard.LockedTargetIndex != 1)
            {
                throw new InvalidOperationException("Lock-on did not advance to the second enemy.");
            }

            courtyard.CycleTarget();
            courtyard.CycleTarget();
            if (courtyard.LockedTargetIndex != 0)
            {
                throw new InvalidOperationException("Lock-on did not wrap through the group.");
            }
        }
        finally
        {
            instance.Free();
        }
    }

    [Test]
    public void Wave2BRigAndEncounterResetAreLifecycleSafe()
    {
        long before = (long)Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount);
        Node? instance = InstantiateGreybox();
        try
        {
            if (!string.Equals(instance.GetNodeOrNull("PlayerBlockout/Rig/Skeleton/TwoBoneIK")?.GetClass(), "TwoBoneIK3D", StringComparison.Ordinal)
                || !string.Equals(instance.GetNodeOrNull("PlayerBlockout/Rig/SlashTrail")?.GetClass(), "Trail3D", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Wave 2B native IK or trail nodes are missing.");
            }

            if (instance.GetNodeOrNull("SparringCourtyardController") is not SparringCourtyardController courtyard)
            {
                throw new InvalidOperationException("Wave 2B courtyard controller is missing.");
            }

            courtyard.SetEncounterMode(3);
            courtyard.ResetEncounter();
            if (courtyard.ActiveEnemyCount != 3 || courtyard.ActiveTokenCount != 0
                || courtyard.PlayerSnapshot.Health <= 0.0f)
            {
                throw new InvalidOperationException("Encounter reset did not restore the 1v3 state.");
            }

            for (int index = 0; index < 3; index++)
            {
                if (courtyard.GetEnemySnapshot(index).Health <= 0.0f)
                {
                    throw new InvalidOperationException("An enemy was not reset to full health.");
                }
            }
        }
        finally
        {
            instance.Free();
        }

        long after = (long)Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount);
        if (after != before)
        {
            throw new InvalidOperationException($"Encounter teardown changed orphan count from {before} to {after}.");
        }
    }

    [Test]
    public void NodeLifecycleLeavesNoOrphan()
    {
        long before = (long)Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount);
        var node = new Node();
        TestScene.AddChild(node);
        node.Free();
        long after = (long)Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount);

        if (after != before)
        {
            throw new InvalidOperationException(
                $"Orphan node count changed from {before} to {after}."
            );
        }
    }

    private Node InstantiateGreybox()
    {
        PackedScene? packedScene = GD.Load<PackedScene>("res://Game.tscn");
        if (packedScene is null)
        {
            throw new InvalidOperationException("Unable to load res://Game.tscn.");
        }

        Node? instance = packedScene.Instantiate();
        if (instance is null)
        {
            throw new InvalidOperationException("Unable to instantiate res://Game.tscn.");
        }

        TestScene.AddChild(instance);
        return instance;
    }
}
