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
