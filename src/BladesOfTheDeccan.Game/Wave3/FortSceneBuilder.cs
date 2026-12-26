namespace BladesOfTheDeccan.Game.Wave3;

using System;
using Godot;
using GodotEnvironment = Godot.Environment;

/// <summary>Builds the Wave 3 Sahyadri fort, cave, routes, and monsoon blockout.</summary>
public sealed class FortSceneBuilder : IDisposable
{
    private readonly Node3D _root;
    private readonly ShaderMaterial _wetStone;
    private readonly ShaderMaterial _rainMaterial;
    private readonly StandardMaterial3D _darkStone;

    /// <summary>Creates a builder for one scene root.</summary>
    public FortSceneBuilder(Node3D root)
    {
        _root = root ?? throw new ArgumentNullException(nameof(root));
        Texture2D? diffuse = GD.Load<Texture2D>(
            "res://assets/textures/basalt/volcanic_rock_tiles_diff_2k.jpg"
        );
        Texture2D? normal = GD.Load<Texture2D>(
            "res://assets/textures/basalt/volcanic_rock_tiles_nor_gl_1k.jpg"
        ) ?? diffuse;
        Shader wetShader = GD.Load<Shader>("res://shaders/monsoon_wet_stone.gdshader")
            ?? throw new InvalidOperationException("Unable to load the monsoon wet-stone shader.");
        _wetStone = new ShaderMaterial { Shader = wetShader };
        _wetStone.SetShaderParameter("albedo_texture", diffuse);
        _wetStone.SetShaderParameter("normal_texture", normal);
        _wetStone.SetShaderParameter("wetness", 0.65f);
        _wetStone.SetShaderParameter("rain_intensity", 0.55f);
        Shader rainShader = GD.Load<Shader>("res://shaders/rain_sheen.gdshader")
            ?? throw new InvalidOperationException("Unable to load the rain-sheen shader.");
        _rainMaterial = new ShaderMaterial { Shader = rainShader };
        _rainMaterial.SetShaderParameter("rain_intensity", 0.55f);
        _darkStone = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.16f, 0.18f, 0.20f),
            Roughness = 0.82f,
        };
    }

    /// <summary>Gets the Terrain3D integration and its procedural fallback.</summary>
    public Terrain3DAdapter Terrain { get; private set; } = null!;

    /// <summary>Gets the rain emitter used by the monsoon preset.</summary>
    public Node3D Rain { get; private set; } = null!;

    /// <summary>Gets the shared wet-stone material.</summary>
    public ShaderMaterial WetStone => _wetStone;

    /// <summary>Disposes materials owned by the blockout builder.</summary>
    public void Dispose()
    {
        _wetStone.Dispose();
        _rainMaterial.Dispose();
        _darkStone.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>Builds all Wave 3 geometry and environmental nodes.</summary>
    public void Build()
    {
        BuildTerrain();
        BuildGround();
        BuildFort();
        BuildCave();
        BuildPropsAndMarkers();
        BuildEnvironment();
    }

    private void BuildTerrain()
    {
        Terrain = new Terrain3DAdapter
        {
            Name = "Terrain3DIntegration",
            TerrainSizeMeters = 128.0f,
            VertexSpacing = 2.0f,
            HoleMin = new Vector3(4.0f, 0.0f, 0.0f),
            HoleMax = new Vector3(22.0f, 0.0f, 24.0f),
        };
        _root.AddChild(Terrain);
    }

    private void BuildGround()
    {
        SolidBox("CourtyardFloor", new Vector3(-4.0f, -0.1f, 0.0f), new Vector3(16.0f, 0.2f, 20.0f));
        SolidBox("EasternCourtyardFloor", new Vector3(8.0f, -0.1f, -5.0f), new Vector3(8.0f, 0.2f, 10.0f));
        SolidBox("FrontalApproach", new Vector3(0.0f, -0.1f, 18.0f), new Vector3(8.0f, 0.2f, 16.0f));
        SolidBox("VerticalApproach", new Vector3(-12.0f, -0.1f, 16.0f), new Vector3(4.0f, 0.2f, 8.0f));
        SolidBox("CaveApproach", new Vector3(16.0f, -0.1f, 28.0f), new Vector3(4.0f, 0.2f, 8.0f));
    }

    private void BuildFort()
    {
        PackedScene kit = GD.Load<PackedScene>("res://assets/blockout/wave3_fort_kit.glb")
            ?? throw new InvalidOperationException("Unable to load the verified Wave 3 fort kit.");
        Node? source = kit.Instantiate();
        if (source is null)
        {
            throw new InvalidOperationException("The Wave 3 fort kit did not instantiate.");
        }

        try
        {
            AddModule(source, "Gomukhi_Gate", "Gomukhi_Gate", Vector3.Zero);
            AddTatbandi(source, "Tatbandi_Wall_Front_W1", new Vector3(-9.0f, 0.0f, 10.0f), false);
            AddTatbandi(source, "Tatbandi_Wall_Front_W2", new Vector3(-5.0f, 0.0f, 10.0f), false);
            AddTatbandi(source, "Tatbandi_Wall_Front_E1", new Vector3(5.0f, 0.0f, 10.0f), false);
            AddTatbandi(source, "Tatbandi_Wall_Front_E2", new Vector3(9.0f, 0.0f, 10.0f), false);
            string[] backX = { "-10", "-6", "-2", "2", "6", "10" };
            foreach (string x in backX)
            {
                AddTatbandi(source, $"Tatbandi_Wall_Back_{x}", new Vector3(float.Parse(x, System.Globalization.CultureInfo.InvariantCulture), 0.0f, -10.0f), false);
            }

            string[] westZ = { "-8", "-4", "0", "4", "8" };
            foreach (string z in westZ)
            {
                AddTatbandi(source, $"Tatbandi_Wall_West_{z}", new Vector3(-10.0f, 0.0f, float.Parse(z, System.Globalization.CultureInfo.InvariantCulture)), true);
            }

            string[] eastZ = { "-8", "-4", "0", "8" };
            foreach (string z in eastZ)
            {
                AddTatbandi(source, $"Tatbandi_Wall_East_{z}", new Vector3(10.0f, 0.0f, float.Parse(z, System.Globalization.CultureInfo.InvariantCulture)), true);
            }

            AddModule(source, "Buruj_Tower", "Buruj_East_Front", new Vector3(12.0f, 0.0f, 12.0f));
            AddModule(source, "Buruj_Tower", "Buruj_West_Back", new Vector3(-12.0f, 0.0f, -12.0f));
            AddModule(source, "Buruj_Tower", "Buruj_East_Back", new Vector3(12.0f, 0.0f, -12.0f));
            AddModule(source, "Toffkhaana_Vault", "Toffkhaana_Vault", new Vector3(6.0f, 0.0f, -6.0f));
            AddCharya(source, "Charya_West_1", new Vector3(-10.65f, 4.4f, -4.0f));
            AddCharya(source, "Charya_West_2", new Vector3(-10.65f, 4.4f, 0.0f));
            AddCharya(source, "Charya_West_3", new Vector3(-10.65f, 4.4f, 4.0f));

            AddGateCollision();
            AddTowerCollision(12.0f, 12.0f);
            AddTowerCollision(-12.0f, -12.0f);
            AddTowerCollision(12.0f, -12.0f);
            SolidBox("Toffkhaana_Vault_Collision", new Vector3(6.0f, 2.0f, -6.0f), new Vector3(4.0f, 4.0f, 4.0f), material: _darkStone, collisionOnly: true);
        }
        finally
        {
            source.Free();
        }
    }

    private void AddTatbandi(Node source, string name, Vector3 position, bool rotated)
    {
        Vector3 rotation = rotated ? new Vector3(0.0f, 90.0f, 0.0f) : Vector3.Zero;
        AddModule(source, "Tatbandi_Wall", name, position, rotation);
        Vector3 wallSize = rotated ? new Vector3(2.0f, 4.0f, 4.0f) : new Vector3(4.0f, 4.0f, 2.0f);
        Vector3 copingSize = rotated ? new Vector3(2.0f, 0.4f, 4.0f) : new Vector3(4.0f, 0.4f, 2.0f);
        SolidBox(name + "_WallCollision", position + new Vector3(0.0f, 2.0f, 0.0f), wallSize, collisionOnly: true);
        SolidBox(name + "_CopingCollision", position + new Vector3(0.0f, 4.2f, 0.0f), copingSize, collisionOnly: true);
    }

    private void AddCharya(Node source, string name, Vector3 position)
    {
        AddModule(source, "Charya_Battlement", name, position, new Vector3(0.0f, 90.0f, 0.0f), new Vector3(1.0f, 1.0f, 0.35f));
        SolidBox(name + "_BaseCollision", position + new Vector3(0.0f, 1.0f, 0.0f), new Vector3(0.7f, 2.0f, 4.0f), collisionOnly: true);
        SolidBox(name + "_MerlonCollision", position + new Vector3(0.0f, 2.5f, 0.0f), new Vector3(0.7f, 1.0f, 3.0f), collisionOnly: true);
    }

    private void AddGateCollision()
    {
        SolidBox("Gomukhi_PillarLeft_Collision", new Vector3(-2.0f, 2.0f, 10.0f), new Vector3(2.0f, 4.0f, 2.0f), collisionOnly: true);
        SolidBox("Gomukhi_PillarRight_Collision", new Vector3(2.0f, 2.0f, 10.0f), new Vector3(2.0f, 4.0f, 2.0f), collisionOnly: true);
        SolidBox("Gomukhi_Arch_Collision", new Vector3(0.0f, 4.0f, 10.0f), new Vector3(6.0f, 2.0f, 2.0f), collisionOnly: true);
    }

    private void AddTowerCollision(float x, float z)
    {
        SolidBox($"Buruj_{x}_{z}_TowerCollision", new Vector3(x, 3.0f, z), new Vector3(4.0f, 6.0f, 4.0f), collisionOnly: true);
        SolidBox($"Buruj_{x}_{z}_CapCollision", new Vector3(x, 6.2f, z), new Vector3(4.6f, 0.4f, 4.6f), collisionOnly: true);
    }

    private void BuildCave()
    {
        PackedScene kit = GD.Load<PackedScene>("res://assets/blockout/wave3_fort_kit.glb")
            ?? throw new InvalidOperationException("Unable to load the basalt cave module.");
        Node? source = kit.Instantiate();
        if (source is null)
        {
            throw new InvalidOperationException("The basalt cave kit did not instantiate.");
        }

        try
        {
            float[] centers = { 16.0f, 10.0f, 4.0f };
            for (int index = 0; index < centers.Length; index++)
            {
                float z = centers[index];
                Node3D? module = AddModule(
                    source,
                    "Basalt_Cave_Tunnel",
                    $"Basalt_Cave_Tunnel_{index + 1}",
                    new Vector3(16.0f, -1.2f, z)
                );
                if (index == 2)
                {
                    if (module.FindChild("Basalt_Cave_Tunnel_LOD0_WallLeft1", true, false) is Node3D opening)
                    {
                        opening.Visible = false;
                    }
                }

                SolidBox($"Cave_Floor_{index + 1}", new Vector3(16.0f, -1.3f, z), new Vector3(4.0f, 0.2f, 6.0f), collisionOnly: true);
                SolidBox($"Cave_Roof_{index + 1}", new Vector3(16.0f, 2.3f, z), new Vector3(4.0f, 1.0f, 6.0f), collisionOnly: true);
                float[] offsets = { -2.0f, 0.0f, 2.0f };
                foreach (float offset in offsets)
                {
                    if (index != 2 || offset != 0.0f)
                    {
                        SolidBox($"Cave_WestWall_{index}_{offset}", new Vector3(14.0f, 0.3f, z + offset), new Vector3(1.0f, 4.0f, 2.0f), collisionOnly: true);
                    }

                    SolidBox($"Cave_EastWall_{index}_{offset}", new Vector3(18.0f, 0.3f, z + offset), new Vector3(1.0f, 4.0f, 2.0f), collisionOnly: true);
                }
            }

            AddModule(source, "Chor_Darwaja_Postern", "Chor_Darwaja_Postern", new Vector3(10.0f, -1.2f, 4.0f), new Vector3(0.0f, 90.0f, 0.0f));
            SolidBox("Chor_Darwaja_Left_Collision", new Vector3(10.0f, 0.3f, 5.5f), new Vector3(2.0f, 3.0f, 1.0f), collisionOnly: true);
            SolidBox("Chor_Darwaja_Right_Collision", new Vector3(10.0f, 0.3f, 2.5f), new Vector3(2.0f, 3.0f, 1.0f), collisionOnly: true);
            SolidBox("Chor_Darwaja_Lintel_Collision", new Vector3(10.0f, 2.0f, 4.0f), new Vector3(2.0f, 0.8f, 4.0f), collisionOnly: true);
            SolidBox("Cave_Postern_CorridorFloor", new Vector3(10.0f, -1.3f, 4.0f), new Vector3(8.0f, 0.2f, 4.0f));
            SolidBox("Cave_Entrance_Ramp", new Vector3(16.0f, -0.6f, 21.0f), new Vector3(4.0f, 0.2f, 6.2f), new Vector3(-MathF.Atan2(1.2f, 6.0f), 0.0f, 0.0f));
            SolidBox("Cave_Exit_Ramp", new Vector3(4.0f, -0.6f, 4.0f), new Vector3(4.2f, 0.2f, 4.0f), new Vector3(0.0f, 0.0f, -MathF.Atan2(1.2f, 4.0f)));
        }
        finally
        {
            source.Free();
        }
    }

    private Node3D AddModule(
        Node source,
        string moduleName,
        string name,
        Vector3 position,
        Vector3? rotation = null,
        Vector3? scale = null
    )
    {
        Node? module = source.FindChild(moduleName, true, false);
        if (module?.Duplicate() is not Node3D copy)
        {
            throw new InvalidOperationException($"Missing or invalid Wave 3 module: {moduleName}");
        }

        foreach (Node child in copy.GetChildren())
        {
            string childName = child.Name.ToString();
            if (childName.Contains("Collider", StringComparison.Ordinal)
                || childName.Contains("_LOD1", StringComparison.Ordinal)
                || childName.Contains("_LOD2", StringComparison.Ordinal)
                || childName.StartsWith("RouteMarker", StringComparison.Ordinal))
            {
                child.Free();
            }
        }

        copy.Name = name;
        copy.Position = position;
        copy.Rotation = rotation ?? Vector3.Zero;
        copy.Scale = scale ?? Vector3.One;
        _root.AddChild(copy);
        foreach (Node node in copy.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (node is MeshInstance3D mesh)
            {
                mesh.MaterialOverride = _wetStone;
            }
        }

        return copy;
    }

    private void BuildPropsAndMarkers()
    {
        PackedScene props = GD.Load<PackedScene>("res://assets/blockout/wave3_stealth_props.glb")
            ?? throw new InvalidOperationException("Unable to load Wave 3 stealth props.");
        Node? source = props.Instantiate();
        if (source is null)
        {
            throw new InvalidOperationException("The stealth prop kit did not instantiate.");
        }

        try
        {
            AddProp(source, "Wagh_Nakh", "Wagh_Nakh_Pickup", new Vector3(-2.0f, 0.2f, 2.0f));
            AddProp(source, "Mashal", "Mashal_Pickup", new Vector3(2.0f, 0.2f, 2.0f));
        }
        finally
        {
            source.Free();
        }

        AddMarker("Route_Vertical_Start", FortRouteCatalog.Get(FortRouteId.Vertical).Start);
        AddMarker("Route_Vertical_Rampart", FortRouteCatalog.Get(FortRouteId.Vertical).Checkpoints[1]);
        AddMarker("Route_Cave_Start", FortRouteCatalog.Get(FortRouteId.Cave).Start);
        AddMarker("Route_Cave_Tunnel", FortRouteCatalog.Get(FortRouteId.Cave).Checkpoints[1]);
        AddMarker("Route_Cave_Postern", FortRouteCatalog.Get(FortRouteId.Cave).Checkpoints[2]);
        AddMarker("Route_Frontal_Start", FortRouteCatalog.Get(FortRouteId.Frontal).Start);
        AddMarker("Route_Frontal_Gate", FortRouteCatalog.Get(FortRouteId.Frontal).Checkpoints[1]);
        AddMarker("Inner_Courtyard_Objective", Vector3.Zero);
        AddLabel("Gomukhi_Label", "GOMUKHI", new Vector3(0.0f, 5.8f, 10.0f));
        AddLabel("Chor_Darwaja_Label", "CHOR DARWAJA", new Vector3(10.0f, 2.8f, 4.0f));
        AddLabel("Objective_Label", "INNER COURTYARD", new Vector3(0.0f, 2.5f, 0.0f));
    }

    private void AddProp(Node source, string propName, string name, Vector3 position)
    {
        if (source.FindChild(propName, true, false)?.Duplicate() is not Node3D prop)
        {
            throw new InvalidOperationException($"Missing stealth prop: {propName}");
        }

        prop.Name = name;
        prop.Position = position;
        prop.Scale = new Vector3(0.5f, 0.5f, 0.5f);
        _root.AddChild(prop);
    }

    private void AddMarker(string name, Vector3 position)
    {
        var marker = new Marker3D { Name = name, Position = position };
        marker.SetMeta("wave3_route_marker", true);
        _root.AddChild(marker);
    }

    private void AddLabel(string name, string text, Vector3 position)
    {
        _root.AddChild(new Label3D
        {
            Name = name,
            Text = text,
            Position = position,
            FontSize = 48,
            PixelSize = 0.005f,
            Modulate = new Color(0.95f, 0.82f, 0.55f),
        });
    }

    private void BuildEnvironment()
    {
        Texture2D? skyTexture = GD.Load<Texture2D>("res://assets/sky/qwantani_night_puresky_1k.hdr");
        var environment = new GodotEnvironment
        {
            BackgroundMode = GodotEnvironment.BGMode.Sky,
            Sky = skyTexture is null ? null : new Sky { SkyMaterial = new PanoramaSkyMaterial { Panorama = skyTexture } },
            AmbientLightSource = GodotEnvironment.AmbientSource.Color,
            AmbientLightColor = new Color(0.28f, 0.34f, 0.46f),
            AmbientLightEnergy = 0.45f,
            TonemapMode = GodotEnvironment.ToneMapper.Filmic,
        };
        _root.AddChild(new WorldEnvironment { Name = "MonsoonWorldEnvironment", Environment = environment });
        _root.AddChild(new DirectionalLight3D
        {
            Name = "MonsoonMoon",
            RotationDegrees = new Vector3(-38.0f, -28.0f, 0.0f),
            LightColor = new Color(0.55f, 0.65f, 0.90f),
            LightEnergy = 0.35f,
            ShadowEnabled = true,
        });
        Rain = new Node3D
        {
            Name = "MonsoonRain",
            Position = new Vector3(0.0f, 14.0f, 8.0f),
        };
        AddRainCurtain("RainCurtainA", Vector3.Zero);
        AddRainCurtain("RainCurtainB", new Vector3(0.0f, 90.0f, 0.0f));
        _root.AddChild(Rain);
    }

    private void AddRainCurtain(string name, Vector3 rotation)
    {
        Rain.AddChild(new MeshInstance3D
        {
            Name = name,
            Mesh = new QuadMesh
            {
                Size = new Vector2(60.0f, 20.0f),
                Material = _rainMaterial,
            },
            RotationDegrees = rotation,
        });
    }

    private void SolidBox(
        string name,
        Vector3 center,
        Vector3 size,
        Vector3? rotation = null,
        Material? material = null,
        bool collisionOnly = false
    )
    {
        var body = new StaticBody3D
        {
            Name = name,
            Position = center,
            Rotation = rotation ?? Vector3.Zero,
            CollisionLayer = 4,
            CollisionMask = 0,
        };
        if (!collisionOnly)
        {
            body.AddChild(new MeshInstance3D
            {
                Name = "Mesh",
                Mesh = new BoxMesh { Size = size },
                MaterialOverride = material ?? _wetStone,
            });
        }

        body.AddChild(new CollisionShape3D
        {
            Name = "Collision",
            Shape = new BoxShape3D { Size = size },
        });
        _root.AddChild(body);
    }
}
