namespace BladesOfTheDeccan.Game.Tests;

using System;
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

        try
        {
            TestScene.AddChild(instance);
            string[] requiredNodes =
            {
                "Ground",
                "PlayerBlockout",
                "GreyboxCamera",
                "GreyboxSun",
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
}
