namespace BladesOfTheDeccan.Game.Wave3;

using System;
using Godot;

/// <summary>
/// Optional Godot adapter for a native Terrain3D heightfield with a real cave hole.
/// The native classes are accessed through ClassDB so the game remains Pure C# at
/// the gameplay boundary and does not need a generated Terrain3D binding package.
/// </summary>
public partial class Terrain3DAdapter : Node3D
{
    /// <summary>Gets or sets the square terrain extent in metres.</summary>
    [Export]
    public float TerrainSizeMeters { get; set; } = 128.0f;

    /// <summary>Gets or sets the heightfield vertex spacing in metres.</summary>
    [Export]
    public float VertexSpacing { get; set; } = 2.0f;

    /// <summary>Gets or sets the world-space minimum of the cave opening.</summary>
    [Export]
    public Vector3 HoleMin { get; set; } = new(4.0f, 0.0f, 0.0f);

    /// <summary>Gets or sets the world-space maximum of the cave opening.</summary>
    [Export]
    public Vector3 HoleMax { get; set; } = new(22.0f, 0.0f, 24.0f);

    /// <summary>Gets the native terrain node, or null when using the fallback.</summary>
    public Node3D? NativeTerrain { get; private set; }

    /// <summary>Gets whether the native Terrain3D path was initialized.</summary>
    public bool UsesNativeTerrain { get; private set; }

    /// <summary>Gets the number of control-map hole samples written.</summary>
    public int HoleSampleCount { get; private set; }

    public override void _Ready() => Build();

    /// <summary>Builds native terrain when available and a collision-safe fallback otherwise.</summary>
    public void Build()
    {
        HoleSampleCount = 0;
        UsesNativeTerrain = false;
        if (!ClassDB.ClassExists("Terrain3D") || !ClassDB.CanInstantiate("Terrain3D"))
        {
            BuildFallback();
            return;
        }

        try
        {
            BuildNative();
        }
        catch (InvalidOperationException error)
        {
            UseFallbackAfterNativeError(error);
        }
        catch (ArgumentException error)
        {
            UseFallbackAfterNativeError(error);
        }
    }

    private void BuildNative()
    {
        GodotObject terrainObject = ClassDB.Instantiate("Terrain3D").AsGodotObject();
        NativeTerrain = terrainObject as Node3D
            ?? throw new InvalidOperationException("Terrain3D did not create a Node3D.");
        NativeTerrain.Name = "Terrain3D";
        NativeTerrain.Set("data_directory", string.Empty);
        NativeTerrain.Set("vertex_spacing", VertexSpacing);
        AddChild(NativeTerrain);

        GodotObject data = NativeTerrain.Get("data").AsGodotObject()
            ?? throw new InvalidOperationException("Terrain3D did not provide its data object.");
        int sampleCount = Math.Max(3, (int)MathF.Ceiling(TerrainSizeMeters / VertexSpacing) + 1);
        Image heights = Image.CreateEmpty(sampleCount, sampleCount, false, Image.Format.Rf);
        float halfExtent = TerrainSizeMeters * 0.5f;
        for (int x = 0; x < sampleCount; x++)
        {
            float worldX = -halfExtent + (x * VertexSpacing);
            for (int z = 0; z < sampleCount; z++)
            {
                float worldZ = -halfExtent + (z * VertexSpacing);
                heights.SetPixel(x, z, new Color(-0.3f, 0.0f, 0.0f, 1.0f));
            }
        }

        var images = new Godot.Collections.Array<Image> { heights, null!, null! };
        data.Call("import_images", images, Vector3.Zero, 0.0f, 1.0f);
        if (data.Call("get_region_count").AsInt32() <= 0)
        {
            throw new InvalidOperationException("Terrain3D did not import the heightfield.");
        }

        for (int x = 0; x < sampleCount; x++)
        {
            float worldX = -halfExtent + (x * VertexSpacing);
            for (int z = 0; z < sampleCount; z++)
            {
                float worldZ = -halfExtent + (z * VertexSpacing);
                Vector3 sample = new(worldX, -0.3f, worldZ);
                if (IsInHole(sample))
                {
                    data.Call("set_control_hole", sample, true);
                    HoleSampleCount++;
                }
            }
        }

        if (HoleSampleCount <= 0)
        {
            throw new InvalidOperationException("Terrain3D did not create cave hole samples.");
        }

        data.Call("update_maps", 1, false, false);
        ConfigureNativeMaterial();
        UsesNativeTerrain = true;
    }

    private void UseFallbackAfterNativeError(Exception error)
    {
        GD.PushWarning($"Terrain3D native initialization failed; using procedural fallback: {error.Message}");
        HoleSampleCount = 0;
        UsesNativeTerrain = false;
        if (NativeTerrain is not null)
        {
            if (NativeTerrain.GetParent() == this)
            {
                RemoveChild(NativeTerrain);
            }

            NativeTerrain.Free();
            NativeTerrain = null;
        }

        BuildFallback();
    }

    private void ConfigureNativeMaterial()
    {
        if (NativeTerrain is null)
        {
            return;
        }

        GodotObject material = NativeTerrain.Get("material").AsGodotObject()
            ?? throw new InvalidOperationException("Terrain3D did not provide its material.");
        material.Set("world_background", 0);
        material.Set("auto_shader_enabled", true);
        Texture2D? basalt = GD.Load<Texture2D>(
            "res://assets/textures/basalt/volcanic_rock_tiles_diff_2k.jpg"
        );
        if (basalt is null || !ClassDB.ClassExists("Terrain3DTextureAsset"))
        {
            return;
        }

        GodotObject textureAsset = ClassDB.Instantiate("Terrain3DTextureAsset").AsGodotObject()
            ?? throw new InvalidOperationException("Terrain3D did not create a texture asset.");
        textureAsset.Set("name", "Basalt");
        textureAsset.Set("albedo_texture", basalt);
        GodotObject assets = NativeTerrain.Get("assets").AsGodotObject()
            ?? throw new InvalidOperationException("Terrain3D did not provide its asset list.");
        assets.Call("set_texture_asset", 0, textureAsset);
    }

    private bool IsInHole(Vector3 point) =>
        point.X >= HoleMin.X && point.X <= HoleMax.X
        && point.Z >= HoleMin.Z && point.Z <= HoleMax.Z;

    private void BuildFallback()
    {
        UsesNativeTerrain = false;
        float halfExtent = TerrainSizeMeters * 0.5f;
        float minX = -halfExtent;
        float maxX = halfExtent;
        float minZ = -halfExtent;
        float maxZ = halfExtent;
        float holeMinX = Math.Clamp(HoleMin.X, minX, maxX);
        float holeMaxX = Math.Clamp(HoleMax.X, minX, maxX);
        float holeMinZ = Math.Clamp(HoleMin.Z, minZ, maxZ);
        float holeMaxZ = Math.Clamp(HoleMax.Z, minZ, maxZ);
        StandardMaterial3D material = CreateFallbackMaterial();

        AddFallbackBox("TerrainWest", new Vector3((minX + holeMinX) * 0.5f, -0.5f, 0.0f),
            new Vector3(holeMinX - minX, 0.4f, TerrainSizeMeters), material);
        AddFallbackBox("TerrainEast", new Vector3((holeMaxX + maxX) * 0.5f, -0.5f, 0.0f),
            new Vector3(maxX - holeMaxX, 0.4f, TerrainSizeMeters), material);
        AddFallbackBox("TerrainNorth", new Vector3((holeMinX + holeMaxX) * 0.5f, -0.5f, (minZ + holeMinZ) * 0.5f),
            new Vector3(holeMaxX - holeMinX, 0.4f, holeMinZ - minZ), material);
        AddFallbackBox("TerrainSouth", new Vector3((holeMinX + holeMaxX) * 0.5f, -0.5f, (holeMaxZ + maxZ) * 0.5f),
            new Vector3(holeMaxX - holeMinX, 0.4f, maxZ - holeMaxZ), material);
    }

    private static StandardMaterial3D CreateFallbackMaterial()
    {
        Texture2D? basalt = GD.Load<Texture2D>(
            "res://assets/textures/basalt/volcanic_rock_tiles_diff_2k.jpg"
        );
        return new StandardMaterial3D
        {
            AlbedoTexture = basalt,
            AlbedoColor = basalt is null ? new Color(0.20f, 0.22f, 0.24f) : Colors.White,
            Uv1Scale = new Vector3(12.0f, 12.0f, 1.0f),
            Roughness = 0.72f,
        };
    }

    private void AddFallbackBox(string name, Vector3 center, Vector3 size, Material material)
    {
        if (size.X <= 0.001f || size.Z <= 0.001f)
        {
            return;
        }

        var body = new StaticBody3D
        {
            Name = name,
            Position = center,
            CollisionLayer = 4,
            CollisionMask = 0,
        };
        body.AddChild(new MeshInstance3D
        {
            Name = "Mesh",
            Mesh = new BoxMesh { Size = size },
            MaterialOverride = material,
        });
        body.AddChild(new CollisionShape3D
        {
            Name = "Collision",
            Shape = new BoxShape3D { Size = size },
        });
        AddChild(body);
    }
}
