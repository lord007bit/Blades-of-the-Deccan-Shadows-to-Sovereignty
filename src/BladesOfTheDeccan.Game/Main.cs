namespace BladesOfTheDeccan.Game;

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
        Error error = GetTree().ChangeSceneToFile("res://Game.tscn");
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
