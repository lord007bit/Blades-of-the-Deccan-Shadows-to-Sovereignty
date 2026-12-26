namespace BladesOfTheDeccan.Game;

using System;
using Godot;
#if DEBUG
using System.Reflection;
using Chickensoft.GoDotTest;
#endif

public partial class Main : Node
{
#if DEBUG
    private TestEnvironment? _testEnvironment;
#endif

    public override void _Ready()
    {
#if DEBUG
        _testEnvironment = TestEnvironment.From(OS.GetCmdlineArgs());
        if (_testEnvironment.ShouldRunTests)
        {
            CallDeferred(nameof(RunTests));
            return;
        }
#endif
        string scenePath = "res://Wave3Fort.tscn";
        foreach (string argument in OS.GetCmdlineArgs())
        {
            if (string.Equals(argument, "--wave2", StringComparison.Ordinal))
            {
                scenePath = "res://Game.tscn";
            }
            else if (string.Equals(argument, "--siege", StringComparison.Ordinal)
                || string.Equals(argument, "--wave4", StringComparison.Ordinal))
            {
                scenePath = "res://SiegeArena.tscn";
            }
        }

        Error error = GetTree().ChangeSceneToFile(scenePath);
        if (error != Error.Ok)
        {
            GD.PushError($"Unable to load the bootstrap scene: {error}");
        }
    }

#if DEBUG
    private void RunTests()
    {
        _ = GoTest.RunTests(Assembly.GetExecutingAssembly(), this, _testEnvironment);
    }
#endif
}
