namespace BladesOfTheDeccan.Game;

using System;
using Godot;
using BladesOfTheDeccan.Game.Combat;
using BladesOfTheDeccan.Game.Rendering;
using BladesOfTheDeccan.Game.UI;
using GodotEnvironment = Godot.Environment;

public partial class GreyboxScene : Node3D
{
    public override void _Ready()
    {
        BuildFloor();
        BuildProp();
        BuildWave2Assets();
        BuildEnvironment();
        BuildCameraAndLight();
        BuildUi();
        AddChild(new SparringCourtyardController
        {
            Name = "SparringCourtyardController",
            Root = this,
        });

        // Telemetry is intentionally not DEBUG-gated: F3 remains available in Release.
        AddChild(new GraphicsPresetController { Name = "GraphicsPresetController" });
        AddChild(new F3TelemetryOverlay { Name = "F3TelemetryOverlay" });
    }

    private void BuildFloor()
    {
        Texture2D basaltTexture = GD.Load<Texture2D>(
            "res://assets/textures/basalt/volcanic_rock_tiles_diff_2k.jpg"
        ) ?? throw new InvalidOperationException("Unable to load the 2K basalt floor texture.");
        var basaltMaterial = new StandardMaterial3D
        {
            AlbedoTexture = basaltTexture,
            Uv1Scale = new Vector3(4.0f, 4.0f, 1.0f),
        };
        AddChild(new MeshInstance3D
        {
            Name = "Ground",
            Mesh = new BoxMesh { Size = new Vector3(12.0f, 0.2f, 12.0f) },
            Position = new Vector3(0.0f, -0.1f, 0.0f),
            MaterialOverride = basaltMaterial,
        });
        var groundCollision = new StaticBody3D
        {
            Name = "GroundCollision",
            Position = new Vector3(0.0f, -0.1f, 0.0f),
            CollisionLayer = 4,
            CollisionMask = 0,
        };
        groundCollision.AddChild(new CollisionShape3D
        {
            Name = "Collision",
            Shape = new BoxShape3D { Size = new Vector3(12.0f, 0.2f, 12.0f) },
        });
        AddChild(groundCollision);
    }

    private void BuildProp()
    {
        PackedScene propScene = GD.Load<PackedScene>(
            "res://assets/blockout/wave1a_blockout_smoke.glb"
        ) ?? throw new InvalidOperationException("Unable to load the Wave 1A GLB prop.");
        Node? propInstance = propScene.Instantiate();
        if (propInstance is not Node3D prop)
        {
            propInstance?.Free();
            throw new InvalidOperationException("The Wave 1A GLB root is not a Node3D.");
        }
        prop.Name = "Wave1A_Blockout";
        prop.Position = new Vector3(2.0f, 0.5f, 0.0f);
        prop.Scale = new Vector3(0.5f, 0.5f, 0.5f);
        AddChild(prop);
    }

    private void BuildWave2Assets()
    {
        AddAssetInstance(
            "res://assets/blockout/wave2_weapons.glb",
            "Wave2WeaponRack",
            new Vector3(0.0f, 0.15f, -2.8f),
            new Vector3(0.5f, 0.5f, 0.5f)
        );
        AddAssetInstance(
            "res://assets/blockout/wave2_courtyard_props.glb",
            "Wave2CourtyardProps",
            Vector3.Zero,
            new Vector3(0.75f, 0.75f, 0.75f)
        );
    }

    private void AddAssetInstance(string path, string name, Vector3 position, Vector3 scale)
    {
        PackedScene scene = GD.Load<PackedScene>(path)
            ?? throw new InvalidOperationException($"Unable to load Wave 2B asset: {path}");
        Node? instance = scene.Instantiate();
        if (instance is not Node3D asset)
        {
            instance?.Free();
            throw new InvalidOperationException($"Wave 2B asset root is not a Node3D: {path}");
        }

        asset.Name = name;
        asset.Position = position;
        asset.Scale = scale;
        AddChild(asset);
    }

    private void BuildEnvironment()
    {
        Texture2D skyTexture = GD.Load<Texture2D>(
            "res://assets/sky/qwantani_noon_puresky_1k.hdr"
        ) ?? throw new InvalidOperationException("Unable to load the 1K sky HDRI.");
        var panoramaMaterial = new PanoramaSkyMaterial { Panorama = skyTexture };
        var sky = new Sky { SkyMaterial = panoramaMaterial };
        var environment = new GodotEnvironment
        {
            BackgroundMode = GodotEnvironment.BGMode.Sky,
            Sky = sky,
        };
        AddChild(new WorldEnvironment
        {
            Name = "WorldEnvironment",
            Environment = environment,
        });
    }

    private void BuildCameraAndLight()
    {
        var camera = new Camera3D
        {
            Name = "GreyboxCamera",
            Position = new Vector3(4.0f, 3.0f, 6.0f),
            Current = true,
        };
        AddChild(camera);
        camera.LookAt(new Vector3(0.0f, 0.8f, 0.0f));
        AddChild(new DirectionalLight3D
        {
            Name = "GreyboxSun",
            RotationDegrees = new Vector3(-50.0f, -30.0f, 0.0f),
        });
    }

    private void BuildUi()
    {
        FontFile font = GD.Load<FontFile>(
            "res://assets/fonts/NotoSansDevanagari-Regular.ttf"
        ) ?? throw new InvalidOperationException("Unable to load the Noto Devanagari font.");
        var ui = new CanvasLayer { Name = "GreyboxUi", Layer = 4 };
        var marathiLabel = new Label
        {
            Name = "MarathiLabel",
            Text = "ब्लेड्स ऑफ द डेक्कन",
            Position = new Vector2(24.0f, 1000.0f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        marathiLabel.AddThemeFontOverride("font", font);
        marathiLabel.AddThemeFontSizeOverride("font_size", 24);
        ui.AddChild(marathiLabel);
        AddChild(ui);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey key
            && key.Pressed
            && !key.Echo
            && key.Keycode == Key.Escape)
        {
            GetViewport().SetInputAsHandled();
            Input.MouseMode = Input.MouseModeEnum.Visible;
            GetTree().Quit();
        }
    }
}
