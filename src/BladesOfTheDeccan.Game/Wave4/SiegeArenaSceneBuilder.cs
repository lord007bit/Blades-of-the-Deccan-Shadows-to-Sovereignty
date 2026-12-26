namespace BladesOfTheDeccan.Game.Wave4;

using System;
using BladesOfTheDeccan.Core.Crowd;
using BladesOfTheDeccan.Game.Rendering;
using Godot;
using GodotEnvironment = Godot.Environment;

/// <summary>Builds the fixed Wave 4B siege set and its pooled presentation resources.</summary>
public sealed class SiegeArenaSceneBuilder : IDisposable
{
    private const int ArchetypeCount = 4;
    private const int RendererCount = 5;
    private const int BannerAnchorCount = 4;
    private const int ArrowCapacity = 64;

    private static readonly string[] Slugs =
    {
        "mavla_swordsman",
        "mavla_ranged",
        "enemy_swordsman",
        "enemy_spearman",
    };

    private readonly Node3D _root;
    private readonly VatCrowdMultiMesh3D[] _renderers = new VatCrowdMultiMesh3D[RendererCount];
    private readonly Node3D[] _banners = new Node3D[BannerAnchorCount];
    private StandardMaterial3D? _groundMaterial;
    private StandardMaterial3D? _debugMaterial;
    private ShaderMaterial? _bannerMaterial;
    private StandardMaterial3D? _arrowMaterial;
    private CylinderMesh? _arrowMesh;
    private MultiMesh? _arrowMultiMesh;
    private Node3D? _tierDebugRoot;
    private bool _disposed;

    /// <summary>Creates a builder for one arena root.</summary>
    /// <param name="root">Scene root that owns the fixed set.</param>
    public SiegeArenaSceneBuilder(Node3D root)
    {
        _root = root ?? throw new ArgumentNullException(nameof(root));
    }

    /// <summary>Gets the four archetype renderers followed by the Tier C renderer.</summary>
    public VatCrowdMultiMesh3D[] Renderers => _renderers;

    /// <summary>Gets the fixed saffron banner anchors.</summary>
    public Node3D[] BannerAnchors => _banners;

    /// <summary>Gets the root toggled by the tier-bound debug control.</summary>
    public Node3D TierDebugRoot => _tierDebugRoot
        ?? throw new InvalidOperationException("The siege set has not been built.");

    /// <summary>Builds all static geometry and fixed presentation nodes.</summary>
    /// <param name="engine">Shared crowd engine used by every renderer.</param>
    public void Build(ConcentricCrowdEngine engine)
    {
        ArgumentNullException.ThrowIfNull(engine);
        _groundMaterial = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.16f, 0.18f, 0.20f),
            Roughness = 0.88f,
        };
        _debugMaterial = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.95f, 0.65f, 0.12f),
            Roughness = 0.7f,
        };
        BuildGroundAndFort();
        BuildEnvironment();
        BuildArchetypeRenderers(engine);
        BuildTierCRenderer(engine);
        BuildBanners();
        BuildSiegeProps();
        BuildArrows();
        BuildTierDebug();
    }

    /// <summary>Updates fixed banner anchors from Core visual contracts.</summary>
    /// <param name="banners">Reusable banner values in stable order.</param>
    public void UpdateBanners(ReadOnlySpan<CrowdBannerVisual> banners)
    {
        for (int index = 0; index < _banners.Length; index++)
        {
            Node3D? banner = _banners[index];
            if (banner is null)
            {
                continue;
            }

            bool active = index < banners.Length;
            banner.Visible = active;
            if (active)
            {
                banner.Position = ToGodot(banners[index].Position);
            }
        }
    }

    /// <summary>Updates the fixed 64-slot arrow arc batch without allocating nodes.</summary>
    /// <param name="arrows">Reusable arrow values in stable pool order.</param>
    public void UpdateArrows(ReadOnlySpan<CrowdArrowVisual> arrows)
    {
        if (_arrowMultiMesh is null)
        {
            return;
        }

        int renderIndex = 0;
        for (int index = 0; index < arrows.Length && renderIndex < ArrowCapacity; index++)
        {
            CrowdArrowVisual arrow = arrows[index];
            if (!arrow.Active)
            {
                continue;
            }

            float progress = Math.Clamp(arrow.Progress, 0.0f, 1.0f);
            Vector3 source = ToGodot(arrow.Source);
            Vector3 destination = ToGodot(arrow.Destination);
            Vector3 position = source.Lerp(destination, progress)
                + new Vector3(0.0f, MathF.Sin(progress * MathF.PI) * 8.0f, 0.0f);
            _arrowMultiMesh.SetInstanceTransform(renderIndex, new Transform3D(Basis.Identity, position));
            renderIndex++;
        }

        _arrowMultiMesh.VisibleInstanceCount = renderIndex;
    }

    /// <summary>Shows or hides the three concentric range rings and labels.</summary>
    /// <param name="visible">Whether debug bounds are visible.</param>
    public void SetTierDebugVisible(bool visible)
    {
        if (_tierDebugRoot is not null)
        {
            _tierDebugRoot.Visible = visible;
        }
    }

    /// <summary>Disposes builder-owned shared resources.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _arrowMultiMesh?.Dispose();
        _arrowMesh?.Dispose();
        _arrowMaterial?.Dispose();
        _bannerMaterial?.Dispose();
        _debugMaterial?.Dispose();
        _groundMaterial?.Dispose();
        _arrowMultiMesh = null;
        _arrowMesh = null;
        _arrowMaterial = null;
        _bannerMaterial = null;
        _debugMaterial = null;
        _groundMaterial = null;
        GC.SuppressFinalize(this);
    }

    private void BuildGroundAndFort()
    {
        SolidBox("SiegeGround", new Vector3(0.0f, -0.25f, 0.0f), new Vector3(320.0f, 0.5f, 320.0f));
        float[] wallX = { -48.0f, -24.0f, 0.0f, 24.0f, 48.0f };
        foreach (float x in wallX)
        {
            SolidBox($"FortWall_{x}", new Vector3(x, 4.0f, -72.0f), new Vector3(22.0f, 8.0f, 3.0f), true);
        }

        SolidBox("FortWestWall", new Vector3(-82.0f, 4.0f, -36.0f), new Vector3(3.0f, 8.0f, 72.0f), true);
        SolidBox("FortEastWall", new Vector3(82.0f, 4.0f, -36.0f), new Vector3(3.0f, 8.0f, 72.0f), true);
        AddLabel("FortGateLabel", "SIEGE STRESS ARENA", new Vector3(0.0f, 9.0f, -70.0f));
    }

    private void BuildEnvironment()
    {
        var environment = new GodotEnvironment
        {
            BackgroundMode = GodotEnvironment.BGMode.Color,
            BackgroundColor = new Color(0.055f, 0.075f, 0.12f),
            AmbientLightSource = GodotEnvironment.AmbientSource.Color,
            AmbientLightColor = new Color(0.32f, 0.38f, 0.50f),
            AmbientLightEnergy = 0.55f,
        };
        _root.AddChild(new WorldEnvironment { Name = "SiegeWorldEnvironment", Environment = environment });
        _root.AddChild(new DirectionalLight3D
        {
            Name = "SiegeMoon",
            RotationDegrees = new Vector3(-42.0f, -28.0f, 0.0f),
            LightColor = new Color(0.62f, 0.70f, 0.92f),
            LightEnergy = 0.55f,
            ShadowEnabled = true,
        });
    }

    private void BuildArchetypeRenderers(ConcentricCrowdEngine engine)
    {
        for (int index = 0; index < ArchetypeCount; index++)
        {
            string slug = Slugs[index];
            var renderer = new VatCrowdMultiMesh3D
            {
                Name = $"VatCrowd_{slug}",
                SourceMesh = LoadCombinedArchetypeMesh(slug),
                VatTexture = GD.Load<Texture2D>($"res://assets/textures/vat/wave4a_{slug}_vat.png"),
                Archetype = index,
                TierMask = 3,
                SimulationEnabled = false,
                OwnSourceMesh = true,
                PoolSize = engine.Capacity,
            };
            renderer.SetEngine(engine);
            renderer.SetPhysicsProcess(false);
            _root.AddChild(renderer);
            _renderers[index] = renderer;
        }
    }

    private void BuildTierCRenderer(ConcentricCrowdEngine engine)
    {
        var renderer = new VatCrowdMultiMesh3D
        {
            Name = "VatCrowd_TierC",
            SourceMesh = LoadCombinedArchetypeMesh(Slugs[0]),
            VatTexture = GD.Load<Texture2D>("res://assets/textures/vat/wave4a_mavla_swordsman_vat.png"),
            Archetype = -1,
            TierMask = 4,
            SimulationEnabled = false,
            OwnSourceMesh = true,
            PoolSize = engine.Capacity,
            VisibilityRangeBegin = 55.0f,
            VisibilityRangeEnd = 150.0f,
            VisibilityRangeBeginMargin = 2.0f,
            VisibilityRangeEndMargin = 5.0f,
        };
        renderer.SetEngine(engine);
        renderer.SetPhysicsProcess(false);
        _root.AddChild(renderer);
        _renderers[ArchetypeCount] = renderer;
    }

    private ArrayMesh LoadCombinedArchetypeMesh(string slug)
    {
        PackedScene scene = GD.Load<PackedScene>($"res://assets/blockout/wave4a_{slug}.glb")
            ?? throw new InvalidOperationException($"Unable to load Wave 4A archetype: {slug}");
        // GLB ingestion and mesh combination happen only while the arena is being set up.
        Node? instance = scene.Instantiate();
        if (instance is not Node3D source)
        {
            instance?.Free();
            throw new InvalidOperationException($"Archetype is not a Node3D: {slug}");
        }

        _root.AddChild(source);
        SurfaceTool tool = new();
        try
        {
            tool.Begin(Mesh.PrimitiveType.Triangles);
            int surfaceCount = 0;
            foreach (Node node in source.FindChildren("*", "MeshInstance3D", true, false))
            {
                if (node is not MeshInstance3D meshInstance || meshInstance.Mesh is not { } mesh)
                {
                    continue;
                }

                Transform3D relative = source.GlobalTransform.AffineInverse() * meshInstance.GlobalTransform;
                for (int surface = 0; surface < mesh.GetSurfaceCount(); surface++)
                {
                    tool.AppendFrom(mesh, surface, relative);
                    surfaceCount++;
                }
            }

            if (surfaceCount == 0)
            {
                throw new InvalidOperationException($"Archetype has no mesh surfaces: {slug}");
            }

            return tool.Commit();
        }
        finally
        {
            tool.Dispose();
            source.Free();
        }
    }

    private void BuildBanners()
    {
        PackedScene scene = GD.Load<PackedScene>("res://assets/blockout/wave4a_bhagwa_banners.glb")
            ?? throw new InvalidOperationException("Unable to load Wave 4A Bhagwa banners.");
        Node? instance = scene.Instantiate();
        if (instance is not Node3D template)
        {
            instance?.Free();
            throw new InvalidOperationException("Bhagwa banner asset is not a Node3D.");
        }

        _root.AddChild(template);
        Shader shader = GD.Load<Shader>("res://shaders/bhagwa_banner_wind.gdshader")
            ?? throw new InvalidOperationException("Unable to load the Bhagwa wind shader.");
        _bannerMaterial = new ShaderMaterial { Shader = shader };
        _bannerMaterial.SetShaderParameter("wind_strength", 1.0f);
        _bannerMaterial.SetShaderParameter("bhagwa_tint", new Color(0.85f, 0.32f, 0.04f, 1.0f));
        for (int index = 0; index < BannerAnchorCount; index++)
        {
            Node3D banner = index == 0 ? template : template.Duplicate() as Node3D
                ?? throw new InvalidOperationException("Unable to duplicate a Bhagwa banner anchor.");
            banner.Name = $"BhagwaBannerAnchor{index}";
            banner.Visible = false;
            if (index > 0)
            {
                _root.AddChild(banner);
            }

            foreach (Node node in banner.FindChildren("*", "MeshInstance3D", true, false))
            {
                if (node is MeshInstance3D mesh)
                {
                    mesh.MaterialOverride = _bannerMaterial;
                }
            }

            _banners[index] = banner;
        }
    }

    private void BuildSiegeProps()
    {
        PackedScene scene = GD.Load<PackedScene>("res://assets/blockout/wave4a_siege_props.glb")
            ?? throw new InvalidOperationException("Unable to load Wave 4A siege props.");
        Node? instance = scene.Instantiate();
        if (instance is not Node3D props)
        {
            instance?.Free();
            throw new InvalidOperationException("Siege prop asset is not a Node3D.");
        }

        props.Name = "SiegeProps_A";
        props.Position = new Vector3(14.0f, 0.0f, -20.0f);
        _root.AddChild(props);
        if (props.Duplicate() is Node3D second)
        {
            second.Name = "SiegeProps_B";
            second.Position = new Vector3(-18.0f, 0.0f, -34.0f);
            _root.AddChild(second);
        }
    }

    private void BuildArrows()
    {
        _arrowMesh = new CylinderMesh
        {
            TopRadius = 0.025f,
            BottomRadius = 0.025f,
            Height = 0.8f,
            RadialSegments = 6,
            Rings = 1,
        };
        _arrowMaterial = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.95f, 0.72f, 0.28f),
            Roughness = 0.6f,
        };
        _arrowMultiMesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = _arrowMesh,
            InstanceCount = ArrowCapacity,
            VisibleInstanceCount = 0,
        };
        _root.AddChild(new MultiMeshInstance3D
        {
            Name = "VolleyArrowArcs",
            Multimesh = _arrowMultiMesh,
            MaterialOverride = _arrowMaterial,
        });
    }

    private void BuildTierDebug()
    {
        _tierDebugRoot = new Node3D { Name = "TierDebugBounds", Visible = false };
        _root.AddChild(_tierDebugRoot);
        float[] radii = { 18.0f, 55.0f, 150.0f };
        string[] labels = { "TIER A 0-18 m", "TIER B 18-55 m", "TIER C 55-150 m" };
        for (int index = 0; index < radii.Length; index++)
        {
            float radius = radii[index];
            var ring = new MeshInstance3D
            {
                Name = $"TierRing{index}",
                Mesh = new TorusMesh { InnerRadius = radius - 0.12f, OuterRadius = radius + 0.12f },
                MaterialOverride = _debugMaterial,
                Position = new Vector3(0.0f, 0.08f, 0.0f),
            };
            _tierDebugRoot.AddChild(ring);
            _tierDebugRoot.AddChild(new Label3D
            {
                Name = $"TierLabel{index}",
                Text = labels[index],
                Position = new Vector3(0.0f, 2.0f, radius),
                FontSize = 48,
                PixelSize = 0.01f,
                Modulate = new Color(0.98f, 0.78f, 0.30f),
            });
        }
    }

    private void SolidBox(string name, Vector3 center, Vector3 size, bool occluder = false)
    {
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
            MaterialOverride = _groundMaterial,
        });
        body.AddChild(new CollisionShape3D
        {
            Name = "Collision",
            Shape = new BoxShape3D { Size = size },
        });
        _root.AddChild(body);
        if (occluder)
        {
            _root.AddChild(new OccluderInstance3D
            {
                Name = name + "_Occluder",
                Position = center,
                Occluder = new BoxOccluder3D { Size = size },
            });
        }
    }

    private void AddLabel(string name, string text, Vector3 position)
    {
        _root.AddChild(new Label3D
        {
            Name = name,
            Text = text,
            Position = position,
            FontSize = 64,
            PixelSize = 0.01f,
            Modulate = new Color(0.95f, 0.82f, 0.55f),
        });
    }

    private static Vector3 ToGodot(System.Numerics.Vector3 value) => new(value.X, value.Y, value.Z);
}
