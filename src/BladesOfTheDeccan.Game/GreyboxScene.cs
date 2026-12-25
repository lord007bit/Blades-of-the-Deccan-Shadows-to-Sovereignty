namespace BladesOfTheDeccan.Game;

using Godot;
using BladesOfTheDeccan.Game.Rendering;
using BladesOfTheDeccan.Game.UI;

public partial class GreyboxScene : Node3D
{
    public override void _Ready()
    {
        var ground = new MeshInstance3D
        {
            Name = "Ground",
            Mesh = new BoxMesh { Size = new Vector3(12.0f, 0.2f, 12.0f) },
            Position = new Vector3(0.0f, -0.1f, 0.0f),
        };
        AddChild(ground);

        var player = new MeshInstance3D
        {
            Name = "PlayerBlockout",
            Mesh = new CapsuleMesh { Radius = 0.35f, Height = 1.8f },
            Position = new Vector3(0.0f, 0.9f, 0.0f),
        };
        AddChild(player);

        var camera = new Camera3D
        {
            Name = "GreyboxCamera",
            Position = new Vector3(4.0f, 3.0f, 6.0f),
            Current = true,
        };
        AddChild(camera);
        camera.LookAt(new Vector3(0.0f, 0.8f, 0.0f));

        var light = new DirectionalLight3D
        {
            Name = "GreyboxSun",
            RotationDegrees = new Vector3(-50.0f, -30.0f, 0.0f),
        };
        AddChild(light);

        AddChild(new GraphicsPresetController());
        AddChild(new F3TelemetryOverlay());
    }
}
