namespace BladesOfTheDeccan.Game.Tests;

using System;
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
